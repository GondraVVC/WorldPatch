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

    var mapElement = document.getElementById("issues-map");
    if (!mapElement) {
        return;
    }

    var issuesList = $("#issues-list");
    var issuesListEmpty = $("#issues-list-empty");
    var issueDetail = $("#issue-detail");
    var issueDetailEmpty = $("#issue-detail-empty");
    var issueActionStatus = null;
    var alertBox = $("#issues-alert");
    var categoryFilter = $("#filter-category");
    var resolutionFilter = $("#filter-resolution");
    var csrfTokenPromise = null;

    var defaultLat = parseFloat(mapElement.dataset.defaultLat);
    var defaultLng = parseFloat(mapElement.dataset.defaultLng);
    var defaultZoom = parseInt(mapElement.dataset.defaultZoom, 10);

    var map = new maplibregl.Map({
        container: "issues-map",
        style: createRasterStyle(),
        center: [defaultLng, defaultLat],
        zoom: defaultZoom
    });

    map.addControl(new maplibregl.NavigationControl(), "top-right");

    var markers = {};
    var activeIssueId = null;

    map.on("load", function () {
        loadCategories();
        loadVisibleIssues();
    });

    map.on("moveend", function () {
        loadVisibleIssues();
    });

    $("#refresh-issues").on("click", function () {
        loadVisibleIssues();
    });

    categoryFilter.on("change", function () {
        loadVisibleIssues();
    });

    resolutionFilter.on("change", function () {
        loadVisibleIssues();
    });

    function loadCategories() {
        fetch("/api/v1/categories")
            .then(function (response) {
                if (!response.ok) {
                    return [];
                }
                return response.json();
            })
            .then(function (categories) {
                categoryFilter.empty();
                categoryFilter.append(new Option("All categories", ""));
                for (var i = 0; i < categories.length; i++) {
                    var categoryName = pick(categories[i], "name", "Name") || "(category)";
                    var categoryId = pick(categories[i], "id", "Id");
                    categoryFilter.append(new Option(categoryName, categoryId));
                }
            })
            .catch(function () {
                // non-blocking
            });
    }

    function loadVisibleIssues() {
        clearAlert();

        var bounds = map.getBounds();
        var query = new URLSearchParams({
            minLatitude: String(bounds.getSouth()),
            maxLatitude: String(bounds.getNorth()),
            minLongitude: String(bounds.getWest()),
            maxLongitude: String(bounds.getEast()),
            page: "1",
            pageSize: "100"
        });

        var categoryId = categoryFilter.val();
        var resolution = resolutionFilter.val();

        if (categoryId) {
            query.append("categoryId", categoryId);
        }
        if (resolution) {
            query.append("resolutionStatus", resolution);
        }

        fetch("/api/v1/issues?" + query.toString())
            .then(function (response) {
                if (!response.ok) {
                    throw new Error("request failed");
                }
                return response.json();
            })
            .then(function (issues) {
                renderIssues(issues);
            })
            .catch(function () {
                showAlert("warning", "Could not load issues for the selected area.");
            });
    }

    function renderIssues(issues) {
        issuesList.empty();

        var visible = {};
        for (var i = 0; i < issues.length; i++) {
            visible[pick(issues[i], "id", "Id")] = true;
        }

        Object.keys(markers).forEach(function (id) {
            if (!visible[id]) {
                markers[id].remove();
                delete markers[id];
            }
        });

        for (var j = 0; j < issues.length; j++) {
            var issue = issues[j];
            upsertMarker(issue);

            var issueId = pick(issue, "id", "Id");
            var issueTitle = pick(issue, "title", "Title") || "(untitled)";
            var resolutionStatus = pick(issue, "resolutionStatus", "ResolutionStatus") || "Unknown";
            var issueLat = Number(pick(issue, "latitude", "Latitude"));
            var issueLng = Number(pick(issue, "longitude", "Longitude"));

            var button = $("<button></button>")
                .attr("type", "button")
                .addClass("list-group-item list-group-item-action")
                .text(issueTitle + " (" + resolutionStatus + ")")
                .on("click", createFocusHandler(issue));

            issuesList.append(button);
        }

        if (issues.length === 0) {
            issuesListEmpty.removeClass("d-none");
            issueDetailEmpty.removeClass("d-none");
            issueDetail.addClass("d-none").empty();
            activeIssueId = null;
            return;
        }

        issuesListEmpty.addClass("d-none");

        if (!activeIssueId || !visible[activeIssueId]) {
            activeIssueId = pick(issues[0], "id", "Id");
            loadIssueDetail(activeIssueId);
        }
    }

    function createFocusHandler(issue) {
        return function () {
            focusIssue(
                pick(issue, "id", "Id"),
                Number(pick(issue, "latitude", "Latitude")),
                Number(pick(issue, "longitude", "Longitude"))
            );
        };
    }

    function upsertMarker(issue) {
        var issueId = pick(issue, "id", "Id");
        var issueTitle = pick(issue, "title", "Title") || "(untitled)";
        var resolutionStatus = pick(issue, "resolutionStatus", "ResolutionStatus") || "Unknown";
        var issueLat = Number(pick(issue, "latitude", "Latitude"));
        var issueLng = Number(pick(issue, "longitude", "Longitude"));

        if (markers[issueId]) {
            return;
        }

        if (!Number.isFinite(issueLat) || !Number.isFinite(issueLng)) {
            return;
        }

        var popupHtml = "<strong>" + escapeHtml(issueTitle) + "</strong><br/><small>" + escapeHtml(resolutionStatus) + "</small>";
        var popup = new maplibregl.Popup({ offset: 16 }).setHTML(popupHtml);

        var marker = new maplibregl.Marker()
            .setLngLat([issueLng, issueLat])
            .setPopup(popup)
            .addTo(map);

        marker.getElement().addEventListener("click", function () {
            focusIssue(issueId, issueLat, issueLng);
        });

        markers[issueId] = marker;
    }

    function focusIssue(issueId, latitude, longitude) {
        activeIssueId = issueId;
        map.flyTo({ center: [longitude, latitude], zoom: Math.max(map.getZoom(), 15) });
        loadIssueDetail(issueId);
    }

    function loadIssueDetail(issueId) {
        fetch("/api/v1/issues/" + issueId)
            .then(function (response) {
                if (!response.ok) {
                    return null;
                }
                return response.json();
            })
            .then(function (detail) {
                if (!detail) {
                    return;
                }
                renderDetail(detail);
            })
            .catch(function () {
                // keep current detail
            });
    }

    function renderDetail(detail) {
        issueDetailEmpty.addClass("d-none");

        var history = pick(detail, "statusHistory", "StatusHistory") || [];
        var historyItems = "<li>No status history.</li>";

        if (history.length > 0) {
            var rows = [];
            for (var i = 0; i < history.length; i++) {
                var statusType = pick(history[i], "statusType", "StatusType") || "Status";
                var newValue = pick(history[i], "newValue", "NewValue") || "Unknown";
                var changedAt = pick(history[i], "changedAtUtc", "ChangedAtUtc");
                rows.push("<li>" + escapeHtml(statusType) + ": " + escapeHtml(newValue) + " (" + new Date(changedAt).toLocaleString() + ")</li>");
            }
            historyItems = rows.join("");
        }

        var detailTitle = pick(detail, "title", "Title") || "(untitled)";
        var detailDescription = pick(detail, "description", "Description") || "";
        var detailResolution = pick(detail, "resolutionStatus", "ResolutionStatus") || "Unknown";
        var detailLat = pick(detail, "latitude", "Latitude");
        var detailLng = pick(detail, "longitude", "Longitude");

        var html =
            "<h2 class=\"h6\">" + escapeHtml(detailTitle) + "</h2>" +
            "<p class=\"mb-2\">" + escapeHtml(detailDescription) + "</p>" +
            "<p class=\"mb-2\"><strong>Resolution:</strong> " + escapeHtml(detailResolution) + "</p>" +
            "<p class=\"mb-2\"><strong>Coordinates:</strong> " + detailLat + ", " + detailLng + "</p>" +
            "<h3 class=\"h6 mt-3\">Community</h3>" +
            "<div class=\"d-flex gap-2 flex-wrap\">" +
            "<button id=\"issue-follow-btn\" class=\"btn btn-sm btn-outline-primary\" type=\"button\">Follow</button>" +
            "<button id=\"issue-unfollow-btn\" class=\"btn btn-sm btn-outline-secondary\" type=\"button\">Unfollow</button>" +
            "<button id=\"issue-flag-btn\" class=\"btn btn-sm btn-outline-danger\" type=\"button\">Report abuse</button>" +
            "</div>" +
            "<div id=\"issue-action-status\" class=\"small text-muted mt-2\"></div>" +
            "<h3 class=\"h6 mt-3\">Status history</h3>" +
            "<ul class=\"mb-0\">" + historyItems + "</ul>" +
            "<h3 class=\"h6 mt-3\">Comments</h3>" +
            "<div id=\"issue-comments\" class=\"text-muted\">Loading comments...</div>";

        issueDetail.removeClass("d-none").html(html);
        var issueId = pick(detail, "id", "Id");
        issueActionStatus = $("#issue-action-status");
        bindIssueActions(issueId);
        loadIssueComments(issueId);
    }

    function bindIssueActions(issueId) {
        $("#issue-follow-btn").off("click").on("click", function () {
            executeIssueAction(issueId, "POST", "/followers", null, "You are now following this issue.");
        });

        $("#issue-unfollow-btn").off("click").on("click", function () {
            executeIssueAction(issueId, "DELETE", "/followers", null, "You are no longer following this issue.");
        });

        $("#issue-flag-btn").off("click").on("click", function () {
            var reason = window.prompt("Why are you reporting this issue?");
            if (reason === null) {
                return;
            }

            executeIssueAction(issueId, "POST", "/flags", { reason: reason }, "Thanks. Your report was submitted for moderation review.");
        });
    }

    function executeIssueAction(issueId, method, suffix, payload, successMessage) {
        setIssueActionStatus("Submitting...", false);

        sendIssueWriteRequest("/api/v1/issues/" + issueId + suffix, method, payload)
            .then(function (response) {
                if (response.status === 401) {
                    setIssueActionStatus("Sign in to perform this action.", true);
                    return;
                }

                if (response.status === 404) {
                    setIssueActionStatus("This issue is no longer available for that action.", true);
                    return;
                }

                if (!response.ok) {
                    setIssueActionStatus("Could not complete the action.", true);
                    return;
                }

                setIssueActionStatus(successMessage, false);
            })
            .catch(function () {
                setIssueActionStatus("Could not complete the action.", true);
            });
    }

    function sendIssueWriteRequest(url, method, payload) {
        return getCsrfToken()
            .then(function (token) {
                var headers = {};
                if (token) {
                    headers["RequestVerificationToken"] = token;
                }

                if (payload) {
                    headers["Content-Type"] = "application/json";
                }

                return fetch(url, {
                    method: method,
                    headers: headers,
                    body: payload ? JSON.stringify(payload) : undefined
                });
            });
    }

    function getCsrfToken() {
        if (csrfTokenPromise) {
            return csrfTokenPromise;
        }

        csrfTokenPromise = fetch("/api/v1/account/csrf-token")
            .then(function (response) {
                if (!response.ok) {
                    return null;
                }

                return response.json();
            })
            .then(function (payload) {
                return payload ? (pick(payload, "requestToken", "RequestToken") || null) : null;
            })
            .catch(function () {
                return null;
            });

        return csrfTokenPromise;
    }

    function setIssueActionStatus(message, isError) {
        if (!issueActionStatus || issueActionStatus.length === 0) {
            return;
        }

        issueActionStatus
            .removeClass("text-muted text-danger text-success")
            .addClass(isError ? "text-danger" : "text-success")
            .text(message || "");
    }

    function loadIssueComments(issueId) {
        fetch("/api/v1/issues/" + issueId + "/comments")
            .then(function (response) {
                if (!response.ok) {
                    throw new Error("request failed");
                }
                return response.json();
            })
            .then(function (comments) {
                if (activeIssueId !== issueId) {
                    return;
                }

                renderIssueComments(comments || []);
            })
            .catch(function () {
                if (activeIssueId !== issueId) {
                    return;
                }

                var commentsHost = $("#issue-comments");
                commentsHost.text("Could not load comments.");
            });
    }

    function renderIssueComments(comments) {
        var commentsHost = $("#issue-comments");
        if (comments.length === 0) {
            commentsHost.text("No comments yet.");
            return;
        }

        var rows = [];
        for (var i = 0; i < comments.length; i++) {
            var body = pick(comments[i], "body", "Body") || "";
            var createdAt = pick(comments[i], "createdAtUtc", "CreatedAtUtc");
            var createdLabel = createdAt ? new Date(createdAt).toLocaleString() : "";
            rows.push("<li><small class=\"text-muted\">" + escapeHtml(createdLabel) + "</small><br/>" + escapeHtml(body) + "</li>");
        }

        commentsHost.html("<ul class=\"mb-0\">" + rows.join("") + "</ul>");
    }

    function showAlert(type, message) {
        alertBox.removeClass("d-none alert-warning alert-danger alert-success")
            .addClass("alert-" + type)
            .text(message);
    }

    function clearAlert() {
        alertBox.addClass("d-none").removeClass("alert-warning alert-danger alert-success").text("");
    }

    function escapeHtml(input) {
        return String(input)
            .split("&").join("&amp;")
            .split("<").join("&lt;")
            .split(">" ).join("&gt;")
            .split('"').join("&quot;")
            .split("'").join("&#39;");
    }

    function pick(obj, primary, fallback) {
        if (!obj) {
            return null;
        }

        if (obj[primary] !== undefined && obj[primary] !== null) {
            return obj[primary];
        }

        if (obj[fallback] !== undefined && obj[fallback] !== null) {
            return obj[fallback];
        }

        return null;
    }
})();
