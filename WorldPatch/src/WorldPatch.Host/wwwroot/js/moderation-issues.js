(function () {
    var queueContainer = $("#moderation-queue");
    var queueEmpty = $("#queue-empty");
    var flagsContainer = $("#moderation-flags");
    var flagsEmpty = $("#flags-empty");
    var alertBox = $("#moderation-alert");
    var refreshButton = $("#refresh-queue");

    if (!queueContainer.length) {
        return;
    }

    var csrfToken = null;

    refreshButton.on("click", function () {
        loadAll();
    });

    queueContainer.on("click", ".moderation-action", function () {
        var button = $(this);
        var issueId = button.attr("data-issue-id");
        var action = button.attr("data-action");

        var card = button.closest(".moderation-item");
        var reasonInput = card.find(".moderation-reason");
        var reason = String(reasonInput.val() || "").trim();

        if ((action === "reject" || action === "hide") && reason.length === 0) {
            showAlert("warning", "Reject and hide actions require a reason.");
            reasonInput.trigger("focus");
            return;
        }

        submitDecision(issueId, action, reason);
    });

    flagsContainer.on("click", ".flag-action", function () {
        var button = $(this);
        var flagId = button.attr("data-flag-id");
        var action = button.attr("data-action");

        submitFlagDecision(flagId, action);
    });

    loadAll();

    function loadAll() {
        loadQueue();
        loadFlags();
    }

    function loadQueue() {
        clearAlert();

        fetch("/api/v1/moderation/issues?page=1&pageSize=50")
            .then(function (response) {
                if (response.status === 401 || response.status === 403) {
                    throw new Error("You do not have moderation access.");
                }

                if (!response.ok) {
                    throw new Error("Failed to load moderation queue.");
                }

                return response.json();
            })
            .then(function (items) {
                renderQueue(items || []);
            })
            .catch(function (error) {
                renderQueue([]);
                showAlert("danger", error.message || "Failed to load moderation queue.");
            });
    }

    function loadFlags() {
        clearAlert();

        fetch("/api/v1/moderation/issues/flags?page=1&pageSize=50")
            .then(function (response) {
                if (response.status === 401 || response.status === 403) {
                    throw new Error("You do not have moderation access.");
                }

                if (!response.ok) {
                    throw new Error("Failed to load pending abuse flags.");
                }

                return response.json();
            })
            .then(function (items) {
                renderFlags(items || []);
            })
            .catch(function (error) {
                renderFlags([]);
                showAlert("danger", error.message || "Failed to load pending abuse flags.");
            });
    }

    function renderQueue(items) {
        queueContainer.empty();

        if (!Array.isArray(items) || items.length === 0) {
            queueEmpty.removeClass("d-none");
            return;
        }

        queueEmpty.addClass("d-none");

        for (var i = 0; i < items.length; i++) {
            var issue = items[i];
            var issueId = pick(issue, "id", "Id");
            var title = pick(issue, "title", "Title") || "(untitled)";
            var description = pick(issue, "description", "Description") || "";
            var categoryId = pick(issue, "categoryId", "CategoryId");
            var latitude = pick(issue, "latitude", "Latitude");
            var longitude = pick(issue, "longitude", "Longitude");
            var createdAtUtc = pick(issue, "createdAtUtc", "CreatedAtUtc");

            var card = $("<div></div>").addClass("card shadow-sm moderation-item");
            var body = $("<div></div>").addClass("card-body");

            body.append($("<h2></h2>").addClass("h6 mb-2").text(title));
            body.append($("<p></p>").addClass("mb-2").text(description));
            body.append($("<p></p>").addClass("mb-1 text-muted small").text("Category: " + categoryId));
            body.append($("<p></p>").addClass("mb-1 text-muted small").text("Coordinates: " + latitude + ", " + longitude));
            body.append($("<p></p>").addClass("mb-3 text-muted small").text("Submitted: " + formatDate(createdAtUtc)));

            var reasonLabel = $("<label></label>")
                .addClass("form-label small")
                .attr("for", "reason-" + issueId)
                .text("Reason (required for reject/hide)");

            var reasonInput = $("<textarea></textarea>")
                .addClass("form-control form-control-sm moderation-reason")
                .attr("id", "reason-" + issueId)
                .attr("rows", "2")
                .attr("maxlength", "500");

            body.append(reasonLabel);
            body.append(reasonInput);

            var actions = $("<div></div>").addClass("d-flex gap-2 mt-3 flex-wrap");
            actions.append(createActionButton("Approve", "success", issueId, "approve"));
            actions.append(createActionButton("Reject", "warning", issueId, "reject"));
            actions.append(createActionButton("Hide", "danger", issueId, "hide"));

            body.append(actions);
            card.append(body);
            queueContainer.append(card);
        }
    }

    function renderFlags(items) {
        flagsContainer.empty();

        if (!Array.isArray(items) || items.length === 0) {
            flagsEmpty.removeClass("d-none");
            return;
        }

        flagsEmpty.addClass("d-none");

        for (var i = 0; i < items.length; i++) {
            var flag = items[i];
            var flagId = pick(flag, "id", "Id");
            var issueId = pick(flag, "issueId", "IssueId");
            var issueTitle = pick(flag, "issueTitle", "IssueTitle") || "(untitled)";
            var reason = pick(flag, "reason", "Reason") || "";
            var createdAtUtc = pick(flag, "createdAtUtc", "CreatedAtUtc");

            var card = $("<div></div>").addClass("card shadow-sm moderation-item");
            var body = $("<div></div>").addClass("card-body");

            body.append($("<h2></h2>").addClass("h6 mb-2").text(issueTitle));
            body.append($("<p></p>").addClass("mb-2").text(reason));
            body.append($("<p></p>").addClass("mb-1 text-muted small").text("Issue: " + issueId));
            body.append($("<p></p>").addClass("mb-3 text-muted small").text("Flagged: " + formatDate(createdAtUtc)));

            var actions = $("<div></div>").addClass("d-flex gap-2 flex-wrap");
            actions.append(createFlagActionButton("Mark reviewed", "success", flagId, "reviewed"));
            actions.append(createFlagActionButton("Reject flag", "warning", flagId, "rejected"));

            body.append(actions);
            card.append(body);
            flagsContainer.append(card);
        }
    }

    function createActionButton(text, style, issueId, action) {
        return $("<button></button>")
            .attr("type", "button")
            .addClass("btn btn-" + style + " btn-sm moderation-action")
            .attr("data-issue-id", issueId)
            .attr("data-action", action)
            .text(text);
    }

    function createFlagActionButton(text, style, flagId, action) {
        return $("<button></button>")
            .attr("type", "button")
            .addClass("btn btn-" + style + " btn-sm flag-action")
            .attr("data-flag-id", flagId)
            .attr("data-action", action)
            .text(text);
    }

    function submitDecision(issueId, action, reason) {
        clearAlert();
        toggleActions(issueId, true);

        ensureCsrfToken()
            .then(function (token) {
                var headers = { "Content-Type": "application/json" };
                if (token) {
                    headers["X-CSRF-TOKEN"] = token;
                }

                return fetch("/api/v1/moderation/issues/" + issueId + "/" + action, {
                    method: "POST",
                    headers: headers,
                    body: JSON.stringify({ reason: reason })
                });
            })
            .then(function (response) {
                if (response.status === 401 || response.status === 403) {
                    throw new Error("You do not have permission for moderation decisions.");
                }
                if (response.status === 404) {
                    throw new Error("Issue not found or no longer eligible for this decision.");
                }
                if (response.status === 409) {
                    throw new Error("Issue status changed. Refresh queue and retry.");
                }
                if (!response.ok) {
                    throw new Error("Moderation decision failed.");
                }

                showAlert("success", "Decision applied successfully.");
                loadQueue();
            })
            .catch(function (error) {
                showAlert("danger", error.message || "Moderation decision failed.");
            })
            .then(function () {
                toggleActions(issueId, false);
            });
    }

    function submitFlagDecision(flagId, action) {
        clearAlert();
        toggleFlagActions(flagId, true);

        ensureCsrfToken()
            .then(function (token) {
                var headers = { "Content-Type": "application/json" };
                if (token) {
                    headers["X-CSRF-TOKEN"] = token;
                }

                return fetch("/api/v1/moderation/issues/flags/" + flagId + "/" + action, {
                    method: "POST",
                    headers: headers,
                    body: "{}"
                });
            })
            .then(function (response) {
                if (response.status === 401 || response.status === 403) {
                    throw new Error("You do not have permission for flag moderation decisions.");
                }
                if (response.status === 404) {
                    throw new Error("Flag not found or no longer eligible for review.");
                }
                if (response.status === 409) {
                    throw new Error("Flag status changed. Refresh and retry.");
                }
                if (!response.ok) {
                    throw new Error("Flag moderation decision failed.");
                }

                showAlert("success", "Flag decision applied successfully.");
                loadFlags();
            })
            .catch(function (error) {
                showAlert("danger", error.message || "Flag moderation decision failed.");
            })
            .then(function () {
                toggleFlagActions(flagId, false);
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

    function toggleActions(issueId, disabled) {
        queueContainer.find(".moderation-action[data-issue-id='" + issueId + "']").prop("disabled", disabled);
    }

    function toggleFlagActions(flagId, disabled) {
        flagsContainer.find(".flag-action[data-flag-id='" + flagId + "']").prop("disabled", disabled);
    }

    function showAlert(type, message) {
        alertBox.removeClass("d-none alert-success alert-danger alert-warning")
            .addClass("alert-" + type)
            .text(message);
    }

    function clearAlert() {
        alertBox.addClass("d-none").removeClass("alert-success alert-danger alert-warning").text("");
    }

    function formatDate(value) {
        if (!value) {
            return "";
        }

        var date = new Date(value);
        if (isNaN(date.getTime())) {
            return String(value);
        }

        return date.toLocaleString();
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
