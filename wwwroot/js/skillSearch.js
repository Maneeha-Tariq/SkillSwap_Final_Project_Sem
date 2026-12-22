// Live search and filters on the Explore page. Without JavaScript the form still submits normally.
$(function () {
    const form = $("#skillSearchForm");
    if (!form.length) return;

    let timer, request;

    function search() {
        if (request) request.abort(); // an older, slower response must not overwrite a newer one

        const query = form.serialize();
        request = $.get(form.data("search-url"), query)
            .done(html => {
                $("#skillList").html(html);
                history.replaceState(null, "", "?" + query);
            })
            .fail((xhr, status) => {
                if (status !== "abort") {
                    $("#skillList").html('<div class="alert alert-danger">Search failed. Please try again.</div>');
                }
            });
    }

    form.on("submit", e => { e.preventDefault(); clearTimeout(timer); search(); });
    form.on("change", "select", search);
    form.on("input", "input[type=search]", () => {
        clearTimeout(timer);
        timer = setTimeout(search, 300);
    });
});
