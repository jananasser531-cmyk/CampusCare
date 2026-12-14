// CampusCare shared scripts
(function () {
    'use strict';

    // 1) Bootstrap client-side validation for any form with class "needs-validation"
    document.querySelectorAll('.needs-validation').forEach(function (form) {
        form.addEventListener('submit', function (e) {
            if (!form.checkValidity()) {
                e.preventDefault();
                e.stopPropagation();
            }
            form.classList.add('was-validated');
        });
    });

    // 2) Confirm password must match password (Register page)
    var pw = document.getElementById('password');
    var cpw = document.getElementById('confirmPassword');
    if (pw && cpw) {
        var check = function () {
            cpw.setCustomValidity(cpw.value && cpw.value !== pw.value ? 'Passwords do not match.' : '');
        };
        pw.addEventListener('input', check);
        cpw.addEventListener('input', check);
    }

    // 3) Image upload: size/type check + preview (Create Ticket page)
    var file = document.getElementById('image');
    var preview = document.getElementById('imagePreview');
    if (file) {
        file.addEventListener('change', function () {
            var f = file.files[0];
            file.setCustomValidity('');
            if (preview) preview.classList.add('d-none');
            if (!f) return;
            if (!/^image\/(jpeg|png|webp)$/.test(f.type)) {
                file.setCustomValidity('Please choose a JPG, PNG or WEBP image.');
            } else if (f.size > 5 * 1024 * 1024) {
                file.setCustomValidity('Image must be 5 MB or smaller.');
            } else if (preview) {
                preview.src = URL.createObjectURL(f);
                preview.classList.remove('d-none');
            }
            file.reportValidity();
        });
    }

    // 4) My Requests: live search + status/category filter (client-side)
    var rows = document.querySelectorAll('#requestsTable tbody tr[data-status]');
    var q = document.getElementById('searchBox');
    var fs = document.getElementById('statusFilter');
    var fc = document.getElementById('categoryFilter');
    var empty = document.getElementById('noResults');
    function applyFilters() {
        var text = (q && q.value || '').toLowerCase();
        var s = fs ? fs.value : '';
        var c = fc ? fc.value : '';
        var shown = 0;
        rows.forEach(function (r) {
            var ok = (!text || r.textContent.toLowerCase().indexOf(text) > -1)
                  && (!s || r.dataset.status === s)
                  && (!c || r.dataset.category === c);
            r.classList.toggle('d-none', !ok);
            if (ok) shown++;
        });
        if (empty) empty.classList.toggle('d-none', shown !== 0);
    }
    [q, fs, fc].forEach(function (el) { if (el) el.addEventListener('input', applyFilters); });
})();
