(function () {
    var body = $("#categories-body");
    if (!body.length) {
        return;
    }

    var alertBox = $("#categories-alert");
    var refreshButton = $("#refresh-categories");
    var createButton = $("#create-category");
    var csrfToken = null;

    refreshButton.on("click", function () {
        loadCategories();
    });

    createButton.on("click", function () {
        createCategory();
    });

    body.on("click", ".save-category", function () {
        var id = $(this).attr("data-category-id");
        updateCategory(id);
    });

    loadCategories();

    function loadCategories() {
        clearAlert();

        fetch("/api/v1/admin/categories")
            .then(function (response) {
                if (response.status === 401 || response.status === 403) {
                    throw new Error("You do not have administrator access.");
                }

                if (!response.ok) {
                    throw new Error("Failed to load categories.");
                }

                return response.json();
            })
            .then(function (items) {
                renderCategories(items || []);
            })
            .catch(function (error) {
                body.empty();
                showAlert("danger", error.message || "Failed to load categories.");
            });
    }

    function renderCategories(items) {
        body.empty();

        for (var i = 0; i < items.length; i++) {
            var category = items[i];
            var id = pick(category, "id", "Id");
            var name = pick(category, "name", "Name") || "";
            var slug = pick(category, "slug", "Slug") || "";
            var sortOrder = pick(category, "sortOrder", "SortOrder");
            var isActive = !!pick(category, "isActive", "IsActive");

            var row = $("<tr></tr>");
            row.append($("<td></td>").text(id));
            row.append($("<td></td>").append($("<input>").addClass("form-control form-control-sm name-input").attr("data-category-id", id).val(name)));
            row.append($("<td></td>").append($("<input>").addClass("form-control form-control-sm slug-input").attr("data-category-id", id).val(slug)));
            row.append($("<td></td>").append($("<input>").addClass("form-control form-control-sm sort-order-input").attr("data-category-id", id).attr("type", "number").val(sortOrder)));

            var activeCheck = $("<input>")
                .attr("type", "checkbox")
                .addClass("form-check-input is-active-input")
                .attr("data-category-id", id)
                .prop("checked", isActive);

            row.append($("<td></td>").append($("<div></div>").addClass("form-check").append(activeCheck)));
            row.append($("<td></td>").append($("<button></button>")
                .addClass("btn btn-primary btn-sm save-category")
                .attr("type", "button")
                .attr("data-category-id", id)
                .text("Save")));

            body.append(row);
        }
    }

    function createCategory() {
        clearAlert();

        var payload = {
            name: String($("#create-name").val() || "").trim(),
            slug: String($("#create-slug").val() || "").trim(),
            sortOrder: parseInt($("#create-sort-order").val(), 10) || 0,
            isActive: $("#create-is-active").is(":checked")
        };

        ensureCsrfToken()
            .then(function (token) {
                var headers = { "Content-Type": "application/json" };
                if (token) {
                    headers["X-CSRF-TOKEN"] = token;
                }

                return fetch("/api/v1/admin/categories", {
                    method: "POST",
                    headers: headers,
                    body: JSON.stringify(payload)
                });
            })
            .then(function (response) {
                if (response.status === 400) {
                    throw new Error("Category data is invalid.");
                }
                if (response.status === 409) {
                    throw new Error("Category slug already exists.");
                }
                if (response.status === 401 || response.status === 403) {
                    throw new Error("You do not have administrator access.");
                }
                if (!response.ok) {
                    throw new Error("Failed to create category.");
                }

                $("#create-name").val("");
                $("#create-slug").val("");
                $("#create-sort-order").val("0");
                $("#create-is-active").prop("checked", true);

                showAlert("success", "Category created.");
                loadCategories();
            })
            .catch(function (error) {
                showAlert("danger", error.message || "Failed to create category.");
            });
    }

    function updateCategory(id) {
        clearAlert();

        var payload = {
            name: String(body.find(".name-input[data-category-id='" + id + "']").val() || "").trim(),
            slug: String(body.find(".slug-input[data-category-id='" + id + "']").val() || "").trim(),
            sortOrder: parseInt(body.find(".sort-order-input[data-category-id='" + id + "']").val(), 10) || 0,
            isActive: body.find(".is-active-input[data-category-id='" + id + "']").is(":checked")
        };

        ensureCsrfToken()
            .then(function (token) {
                var headers = { "Content-Type": "application/json" };
                if (token) {
                    headers["X-CSRF-TOKEN"] = token;
                }

                return fetch("/api/v1/admin/categories/" + id, {
                    method: "PUT",
                    headers: headers,
                    body: JSON.stringify(payload)
                });
            })
            .then(function (response) {
                if (response.status === 400) {
                    throw new Error("Category data is invalid.");
                }
                if (response.status === 404) {
                    throw new Error("Category not found.");
                }
                if (response.status === 409) {
                    throw new Error("Category slug already exists.");
                }
                if (response.status === 401 || response.status === 403) {
                    throw new Error("You do not have administrator access.");
                }
                if (!response.ok) {
                    throw new Error("Failed to update category.");
                }

                showAlert("success", "Category updated.");
                loadCategories();
            })
            .catch(function (error) {
                showAlert("danger", error.message || "Failed to update category.");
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

    function showAlert(type, message) {
        alertBox.removeClass("d-none alert-success alert-danger alert-warning")
            .addClass("alert-" + type)
            .text(message);
    }

    function clearAlert() {
        alertBox.addClass("d-none")
            .removeClass("alert-success alert-danger alert-warning")
            .text("");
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
