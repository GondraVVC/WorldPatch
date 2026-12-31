(function () {
(function () {
    function createRasterStyle() {
        return {
            version: 8,
            sources: {
                osm: {
                    type: "raster",
                    tiles: [
                        "https://a.tile.openstreetmap.org/{z}/{x}/{y}.png",
                        "https://b.tile.openstreetmap.org/{z}/{x}/{y}.png",
                        "https://c.tile.openstreetmap.org/{z}/{x}/{y}.png"
                    ],
                    tileSize: 256
                }
            },
            layers: [
                {
                    id: "osm",
                    type: "raster",
                    source: "osm"
                }
            ]
        };
    }

    const form = $("#issue-report-form");
    const alertBox = $("#issue-report-alert");
    const categorySelect = $("#issue-category");
    const latitudeInput = $("#issue-latitude");
    const longitudeInput = $("#issue-longitude");
    const submitButton = $("#submit-issue");
    const duplicatesList = $("#nearby-duplicates");
    const duplicatesEmpty = $("#nearby-duplicates-empty");
    const mapElement = document.getElementById("issue-map");
    let duplicateLookupTimeoutId = null;
    let csrfToken = null;

    const defaultLat = parseFloat(mapElement.dataset.defaultLat);
    const defaultLng = parseFloat(mapElement.dataset.defaultLng);
    const defaultZoom = parseInt(mapElement.dataset.defaultZoom, 10);
    let styleFallbackAttempted = false;

    const map = new maplibregl.Map({
        container: "issue-map",
        style: createRasterStyle(),
        center: [defaultLng, defaultLat],
        zoom: defaultZoom
    });

    map.on("error", () => {
        if (styleFallbackAttempted) {
            showAlert("warning", "Map tiles could not be loaded. Check internet access to tile providers.");
            return;
        }

        styleFallbackAttempted = true;
        map.setStyle(createRasterStyle());
    });

    map.addControl(new maplibregl.NavigationControl(), "top-right");

    let marker = new maplibregl.Marker({ draggable: true })
        .setLngLat([defaultLng, defaultLat])
        .addTo(map);

    updateCoordinates(defaultLat, defaultLng);

    marker.on("dragend", () => {
        const lngLat = marker.getLngLat();
        updateCoordinates(lngLat.lat, lngLat.lng);
    });

    map.on("click", (e) => {
        marker.setLngLat(e.lngLat);
        updateCoordinates(e.lngLat.lat, e.lngLat.lng);
    });

    latitudeInput.on("change", syncMarkerFromTextInputs);
    longitudeInput.on("change", syncMarkerFromTextInputs);

    $("#use-my-location").on("click", function () {
        if (!navigator.geolocation) {
            showAlert("warning", "Geolocation is not supported by this browser.");
            return;
        }

        navigator.geolocation.getCurrentPosition(
            (position) => {
                const lat = position.coords.latitude;
                const lng = position.coords.longitude;
                marker.setLngLat([lng, lat]);
                map.flyTo({ center: [lng, lat], zoom: Math.max(defaultZoom, 15) });
                updateCoordinates(lat, lng);
                showAlert("success", "Current location loaded. You can still move the marker manually.");
            },
            () => showAlert("warning", "Could not get GPS location. You can set location manually on the map.")
        );
    });

    loadCategories();

    form.on("submit", async function (event) {
        event.preventDefault();

        const payload = buildPayload();
        if (!payload) {
            return;
        }

        toggleSubmitting(true);
        clearAlert();

        try {
            const headers = { "Content-Type": "application/json" };
            const token = await ensureCsrfToken();
            if (token) {
                headers["X-CSRF-TOKEN"] = token;
            }

            const response = await fetch("/api/v1/issues", {
                method: "POST",
                headers,
                body: JSON.stringify(payload)
            });

            if (response.status === 401) {
                showAlert("warning", "Sign-in is required before submitting issues. Open /account/signin in this browser, then retry.");
                return;
            }

            if (!response.ok) {
                const errorText = await response.text();
                showAlert("danger", errorText || "Issue submission failed.");
                return;
            }

            showAlert("success", "Issue submitted successfully and is pending moderator review.");
            form[0].reset();
            categorySelect.val("");
            marker.setLngLat([defaultLng, defaultLat]);
            map.flyTo({ center: [defaultLng, defaultLat], zoom: defaultZoom });
            updateCoordinates(defaultLat, defaultLng);
        } finally {
            toggleSubmitting(false);
        }
    });

    function updateCoordinates(lat, lng) {
        latitudeInput.val(Number(lat).toFixed(6));
        longitudeInput.val(Number(lng).toFixed(6));
        scheduleDuplicateLookup();
    }

    function syncMarkerFromTextInputs() {
        const lat = parseFloat(latitudeInput.val());
        const lng = parseFloat(longitudeInput.val());

        if (!Number.isFinite(lat) || !Number.isFinite(lng) || lat < -90 || lat > 90 || lng < -180 || lng > 180) {
            return;
        }

        marker.setLngLat([lng, lat]);
        map.flyTo({ center: [lng, lat], zoom: map.getZoom() });
        scheduleDuplicateLookup();
    }

    function scheduleDuplicateLookup() {
        if (duplicateLookupTimeoutId !== null) {
            clearTimeout(duplicateLookupTimeoutId);
        }

        duplicateLookupTimeoutId = setTimeout(loadNearbyDuplicates, 250);
    }

    async function loadNearbyDuplicates() {
        const latitude = parseFloat(latitudeInput.val());
        const longitude = parseFloat(longitudeInput.val());
        if (!Number.isFinite(latitude) || !Number.isFinite(longitude)) {
            return;
        }

        try {
            const query = new URLSearchParams({
                latitude: latitude.toString(),
                longitude: longitude.toString(),
                radiusMeters: "250",
                maxResults: "5"
            });

            const response = await fetch(`/api/v1/issues/nearby-suggestions?${query}`);
            if (!response.ok) {
                return;
            }

            const suggestions = await response.json();
            renderNearbyDuplicates(suggestions);
        } catch {
            // Nonblocking helper only; keep report flow usable even if lookup fails.
        }
    }

    async function ensureCsrfToken() {
        if (csrfToken) {
            return csrfToken;
        }

        try {
            const response = await fetch("/api/v1/account/csrf-token");
            if (!response.ok) {
                return null;
            }

            const payload = await response.json();
            csrfToken = payload.requestToken ?? null;
            return csrfToken;
        } catch {
            return null;
        }
    }

    function renderNearbyDuplicates(suggestions) {
        duplicatesList.empty();

        if (!Array.isArray(suggestions) || suggestions.length === 0) {
            duplicatesEmpty.removeClass("d-none");
            return;
        }

        duplicatesEmpty.addClass("d-none");
        suggestions.forEach((issue) => {
            const distance = Math.round(issue.distanceMeters);
            const item = $("<li></li>")
                .addClass("list-group-item")
            .text(`${issue.title} \u00b7 ${distance} m away`);
            duplicatesList.append(item);
        });
    }

    async function loadCategories() {
        try {
            const response = await fetch("/api/v1/categories");
            if (!response.ok) {
                throw new Error("Could not load categories.");
            }

            const categories = await response.json();
            categorySelect.empty();
            categorySelect.append(new Option("Select a category", ""));
            categories.forEach((category) => {
                const categoryName = category.name ?? category.Name ?? "(category)";
                const categoryId = category.id ?? category.Id ?? "";
                categorySelect.append(new Option(categoryName, categoryId));
            });
        } catch {
            categorySelect.empty();
            categorySelect.append(new Option("Could not load categories", ""));
            categorySelect.prop("disabled", true);
            showAlert("danger", "Categories could not be loaded.");
        }
    }

    function buildPayload() {
        const title = $("#issue-title").val().trim();
        const description = $("#issue-description").val().trim();
        const categoryId = Number(categorySelect.val());
        const latitude = parseFloat(latitudeInput.val());
        const longitude = parseFloat(longitudeInput.val());

        if (!title || !description || !Number.isInteger(categoryId) || !Number.isFinite(latitude) || !Number.isFinite(longitude)) {
            showAlert("warning", "Please complete all required fields.");
            return null;
        }

        if (latitude < -90 || latitude > 90 || longitude < -180 || longitude > 180) {
            showAlert("warning", "Coordinates must be within valid bounds.");
            return null;
        }

        return { title, description, categoryId, latitude, longitude };
    }

    function toggleSubmitting(isSubmitting) {
        submitButton.prop("disabled", isSubmitting);
    }

    function showAlert(type, message) {
        alertBox.removeClass("d-none alert-success alert-danger alert-warning")
            .addClass(`alert-${type}`)
            .text(message);
    }

    function clearAlert() {
        alertBox.addClass("d-none").removeClass("alert-success alert-danger alert-warning").text("");
    }

    scheduleDuplicateLookup();
})();
