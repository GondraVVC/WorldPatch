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

    var form = $("#issue-report-form");
    if (!form.length) {
        return;
    }

    var alertBox = $("#issue-report-alert");
    var categorySelect = $("#issue-category");
    var latitudeInput = $("#issue-latitude");
    var longitudeInput = $("#issue-longitude");
    var submitButton = $("#submit-issue");
    var duplicatesList = $("#nearby-duplicates");
    var duplicatesEmpty = $("#nearby-duplicates-empty");
    var mapElement = document.getElementById("issue-map");

    var duplicateLookupTimeoutId = null;
    var csrfToken = null;

    var defaultLat = parseFloat(mapElement.dataset.defaultLat);
    var defaultLng = parseFloat(mapElement.dataset.defaultLng);
    var defaultZoom = parseInt(mapElement.dataset.defaultZoom, 10);

    var map = new maplibregl.Map({
        container: "issue-map",
        style: createRasterStyle(),
        center: [defaultLng, defaultLat],
        zoom: defaultZoom
    });

    map.addControl(new maplibregl.NavigationControl(), "top-right");

    var marker = new maplibregl.Marker({ draggable: true })
        .setLngLat([defaultLng, defaultLat])
        .addTo(map);

    updateCoordinates(defaultLat, defaultLng);

    marker.on("dragend", function () {
        var lngLat = marker.getLngLat();
        updateCoordinates(lngLat.lat, lngLat.lng);
    });

    map.on("click", function (e) {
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
            function (position) {
                var lat = position.coords.latitude;
                var lng = position.coords.longitude;
                marker.setLngLat([lng, lat]);
                map.flyTo({ center: [lng, lat], zoom: Math.max(defaultZoom, 15) });
                updateCoordinates(lat, lng);
                showAlert("success", "Current location loaded. You can still move the marker manually.");
            },
            function () {
                showAlert("warning", "Could not get GPS location. You can set location manually on the map.");
            }
        );
    });

    loadCategories();

    form.on("submit", function (event) {
        event.preventDefault();

        var payload = buildPayload();
        if (!payload) {
            return;
        }

        toggleSubmitting(true);
        clearAlert();

        ensureCsrfToken()
            .then(function (token) {
                var headers = { "Content-Type": "application/json" };
                if (token) {
                    headers["X-CSRF-TOKEN"] = token;
                }

                return fetch("/api/v1/issues", {
                    method: "POST",
                    headers: headers,
                    body: JSON.stringify(payload)
                });
            })
            .then(function (response) {
                if (response.status === 401) {
                    showAlert("warning", "Sign-in is required before submitting issues. Open /account/signin in this browser, then retry.");
                    return null;
                }

                if (!response.ok) {
                    return response.text().then(function (text) {
                        throw new Error(text || "Issue submission failed.");
                    });
                }

                return response.json();
            })
            .then(function (createdIssue) {
                if (!createdIssue) {
                    return;
                }

                showAlert("success", "Issue submitted successfully and is pending moderator review.");
                form[0].reset();
                categorySelect.val("");
                marker.setLngLat([defaultLng, defaultLat]);
                map.flyTo({ center: [defaultLng, defaultLat], zoom: defaultZoom });
                updateCoordinates(defaultLat, defaultLng);
            })
            .catch(function (error) {
                showAlert("danger", error.message || "Issue submission failed.");
            })
            .then(function () {
                toggleSubmitting(false);
            });
    });

    function updateCoordinates(lat, lng) {
        latitudeInput.val(Number(lat).toFixed(6));
        longitudeInput.val(Number(lng).toFixed(6));
        scheduleDuplicateLookup();
    }

    function syncMarkerFromTextInputs() {
        var lat = parseFloat(latitudeInput.val());
        var lng = parseFloat(longitudeInput.val());

        if (!isFinite(lat) || !isFinite(lng) || lat < -90 || lat > 90 || lng < -180 || lng > 180) {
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

    function loadNearbyDuplicates() {
        var latitude = parseFloat(latitudeInput.val());
        var longitude = parseFloat(longitudeInput.val());
        if (!isFinite(latitude) || !isFinite(longitude)) {
            return;
        }

        var query = new URLSearchParams({
            latitude: String(latitude),
            longitude: String(longitude),
            radiusMeters: "250",
            maxResults: "5"
        });

        fetch("/api/v1/issues/nearby-suggestions?" + query.toString())
            .then(function (response) {
                if (!response.ok) {
                    return [];
                }
                return response.json();
            })
            .then(function (suggestions) {
                renderNearbyDuplicates(suggestions || []);
            })
            .catch(function () {
                // non-blocking helper
            });
    }

    function ensureCsrfToken() {
        if (csrfToken) {
            return Promise.resolve(csrfToken);
        }

        return fetch("/api/v1/account/csrf-token")
            .then(function (response) {
                if (!response.ok) {
                    return null;
                }
                return response.json();
            })
            .then(function (payload) {
                csrfToken = payload ? (payload.requestToken || payload.RequestToken || null) : null;
                return csrfToken;
            })
            .catch(function () {
                return null;
            });
    }

    function renderNearbyDuplicates(suggestions) {
        duplicatesList.empty();

        if (!Array.isArray(suggestions) || suggestions.length === 0) {
            duplicatesEmpty.removeClass("d-none");
            return;
        }

        duplicatesEmpty.addClass("d-none");

        for (var i = 0; i < suggestions.length; i++) {
            var issue = suggestions[i];
            var title = issue.title || issue.Title || "(untitled)";
            var distanceMeters = issue.distanceMeters || issue.DistanceMeters || 0;
            var distance = Math.round(distanceMeters);

            var item = $("<li></li>")
                .addClass("list-group-item")
                .text(title + " · " + distance + " m away");

            duplicatesList.append(item);
        }
    }

    function loadCategories() {
        fetch("/api/v1/categories")
            .then(function (response) {
                if (!response.ok) {
                    throw new Error("Could not load categories.");
                }
                return response.json();
            })
            .then(function (categories) {
                categorySelect.empty();
                categorySelect.append(new Option("Select a category", ""));

                for (var i = 0; i < categories.length; i++) {
                    var categoryName = categories[i].name || categories[i].Name || "(category)";
                    var categoryId = categories[i].id || categories[i].Id || "";
                    categorySelect.append(new Option(categoryName, categoryId));
                }
            })
            .catch(function () {
                categorySelect.empty();
                categorySelect.append(new Option("Could not load categories", ""));
                categorySelect.prop("disabled", true);
                showAlert("danger", "Categories could not be loaded.");
            });
    }

    function buildPayload() {
        var title = String($("#issue-title").val() || "").trim();
        var description = String($("#issue-description").val() || "").trim();
        var categoryId = Number(categorySelect.val());
        var latitude = parseFloat(latitudeInput.val());
        var longitude = parseFloat(longitudeInput.val());

        if (!title || !description || !Number.isInteger(categoryId) || !isFinite(latitude) || !isFinite(longitude)) {
            showAlert("warning", "Please complete all required fields.");
            return null;
        }

        if (latitude < -90 || latitude > 90 || longitude < -180 || longitude > 180) {
            showAlert("warning", "Coordinates must be within valid bounds.");
            return null;
        }

        return {
            title: title,
            description: description,
            categoryId: categoryId,
            latitude: latitude,
            longitude: longitude
        };
    }

    function toggleSubmitting(isSubmitting) {
        submitButton.prop("disabled", isSubmitting);
    }

    function showAlert(type, message) {
        alertBox.removeClass("d-none alert-success alert-danger alert-warning")
            .addClass("alert-" + type)
            .text(message);
    }

    function clearAlert() {
        alertBox.addClass("d-none").removeClass("alert-success alert-danger alert-warning").text("");
    }

    scheduleDuplicateLookup();
})();
