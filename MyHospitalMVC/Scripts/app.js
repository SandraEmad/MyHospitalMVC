// حذف بـ SweetAlert + AJAX: أي زرار عليه class "js-delete"
$(document).on("click", ".js-delete", function () {
    var button = $(this);
    var url = button.data("url");
    var id = button.data("id");
    var name = button.data("name");
    var token = $('input[name="__RequestVerificationToken"]').first().val();

    Swal.fire({
        title: "Are you sure?",
        text: "Delete \"" + name + "\"?",
        icon: "warning",
        showCancelButton: true,
        confirmButtonColor: "#d33",
        confirmButtonText: "Yes, delete it"
    }).then(function (result) {
        if (!result.isConfirmed) return;

        $.post(url, { id: id, __RequestVerificationToken: token })
            .done(function (response) {
                if (response.success) {
                    button.closest("tr").fadeOut(300, function () { $(this).remove(); });
                    toastr.success(response.message);
                } else {
                    toastr.error(response.message);
                }
            })
            .fail(function () {
                toastr.error("Something went wrong. Please try again.");
            });
    });
});

$(document).on("click", ".js-details", function () {
    var url = $(this).data("url");

    $("#detailsModalBody").html("<p class='text-center'>Loading...</p>");
    $("#detailsModal").modal("show");

    $.get(url)
        .done(function (html) {
            $("#detailsModalBody").html(html);
        })
        .fail(function () {
            $("#detailsModalBody").html("<div class='alert alert-danger'>Could not load details.</div>");
        });
});