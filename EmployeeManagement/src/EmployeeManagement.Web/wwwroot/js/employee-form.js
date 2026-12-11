/*
 * Employee form behaviour:
 *   1. Photo: client-side type/size check + preview (server re-validates everything)
 *   2. Cascading location: Pincode -> City -> State -> Country
 *   3. Dynamic past-experience rows: add / remove / re-index / validate
 */
(function () {
    'use strict';

    var form = document.getElementById('employee-form');
    if (!form) { return; }

    var byId = function (id) { return document.getElementById(id); };

    // ------------------------------------------------------------------ 1. Photo
    (function photo() {
        var MAX_BYTES = 2 * 1024 * 1024;
        var ALLOWED_EXT = ['jpg', 'jpeg', 'png'];
        var ALLOWED_TYPES = ['image/jpeg', 'image/png'];

        var input = byId('Photo');
        var preview = byId('photo-preview');
        var placeholder = byId('photo-placeholder');
        var error = byId('photo-error');
        if (!input) { return; }

        function showPreview(src) {
            if (src) {
                preview.src = src;
                preview.classList.remove('d-none');
                placeholder.classList.add('d-none');
            } else {
                preview.removeAttribute('src');
                preview.classList.add('d-none');
                placeholder.classList.remove('d-none');
            }
        }

        function restoreOriginal() {
            showPreview(preview.getAttribute('data-original') || '');
        }

        input.addEventListener('change', function () {
            error.textContent = '';
            var file = input.files && input.files[0];
            if (!file) { restoreOriginal(); return; }

            var ext = (file.name.split('.').pop() || '').toLowerCase();
            if (ALLOWED_EXT.indexOf(ext) === -1 || ALLOWED_TYPES.indexOf(file.type) === -1) {
                error.textContent = 'Only JPG, JPEG and PNG images are allowed.';
                input.value = '';
                restoreOriginal();
                return;
            }
            if (file.size > MAX_BYTES) {
                error.textContent = 'The photo must be 2 MB or smaller.';
                input.value = '';
                restoreOriginal();
                return;
            }
            if (file.size === 0) {
                error.textContent = 'The selected photo is empty.';
                input.value = '';
                restoreOriginal();
                return;
            }

            var reader = new FileReader();
            reader.onload = function (e) { showPreview(e.target.result); };
            reader.readAsDataURL(file);
        });
    })();

    // ------------------------------------------------------------------ 2. Cascading location
    (function location() {
        var pincode = byId('Pincode');
        var city = byId('LocationId');
        var state = byId('StateName');
        var country = byId('CountryName');
        var status = byId('pincode-status');
        var url = form.getAttribute('data-lookup-url');
        var PIN_REGEX = /^[1-9][0-9]{5}$/;
        var timer = null;
        var requestId = 0;

        function setStatus(text, kind) {
            status.textContent = text || '';
            status.className = 'form-text' + (kind ? ' text-' + kind : '');
        }

        function clearLocation() {
            city.innerHTML = '<option value="">-- Select city --</option>';
            state.value = '';
            country.value = '';
        }

        function applySelectedCity() {
            var option = city.options[city.selectedIndex];
            if (option && option.value) {
                state.value = option.getAttribute('data-state') || '';
                country.value = option.getAttribute('data-country') || '';
            } else {
                state.value = '';
                country.value = '';
            }
        }

        function fillCities(locations) {
            clearLocation();
            locations.forEach(function (l) {
                var option = document.createElement('option');
                option.value = l.id;
                option.textContent = l.city;
                option.setAttribute('data-state', l.state);
                option.setAttribute('data-country', l.country);
                city.appendChild(option);
            });

            if (locations.length === 1) {
                city.selectedIndex = 1;
                applySelectedCity();
                setStatus('Location found.', 'success');
            } else {
                setStatus(locations.length + ' localities found for this pincode - please select one.', 'primary');
            }
        }

        function lookup(pin) {
            var current = ++requestId;
            setStatus('Looking up location...', 'muted');

            fetch(url + '?pincode=' + encodeURIComponent(pin), { headers: { 'Accept': 'application/json' } })
                .then(function (response) {
                    if (!response.ok) { throw new Error('HTTP ' + response.status); }
                    return response.json();
                })
                .then(function (data) {
                    if (current !== requestId) { return; }          // a newer pincode was typed meanwhile
                    if (data.status === 'found' && data.locations.length > 0) {
                        fillCities(data.locations);
                    } else if (data.status === 'invalid' || data.status === 'notfound') {
                        clearLocation();
                        setStatus(data.message || 'No location found for this pincode.', 'danger');
                    } else {
                        clearLocation();
                        setStatus(data.message || 'The location service is unavailable. Please try again.', 'danger');
                    }
                })
                .catch(function () {
                    if (current !== requestId) { return; }
                    clearLocation();
                    setStatus('Could not reach the location service. Please try again.', 'danger');
                });
        }

        pincode.addEventListener('input', function () {
            clearTimeout(timer);
            requestId++;                                             // invalidate any in-flight lookup
            clearLocation();                                         // changing the pincode clears city/state/country
            setStatus('');

            var value = pincode.value.trim();
            if (value.length === 0) { return; }
            if (!/^[0-9]*$/.test(value)) { setStatus('Pincode must contain digits only.', 'danger'); return; }
            if (value.length < 6) { return; }
            if (!PIN_REGEX.test(value)) { setStatus('Enter a valid 6-digit pincode.', 'danger'); return; }

            timer = setTimeout(function () { lookup(value); }, 250);
        });

        city.addEventListener('change', applySelectedCity);
    })();

    // ------------------------------------------------------------------ 3. Experience rows
    (function experience() {
        var list = byId('experience-list');
        var template = byId('experience-template');
        var addButton = byId('add-experience');
        var emptyNote = byId('experience-empty');
        var MAX_ROWS = 20;

        function rows() { return Array.prototype.slice.call(list.querySelectorAll('.experience-row')); }

        function toggleEmpty() {
            emptyNote.classList.toggle('d-none', rows().length > 0);
            addButton.disabled = rows().length >= MAX_ROWS;
        }

        // Model binding needs contiguous indexes (0..n-1); rewrite them after every add/remove.
        function reindex() {
            rows().forEach(function (row, i) {
                row.querySelectorAll('[name]').forEach(function (el) {
                    el.name = el.name.replace(/^Experiences\[[^\]]*\]/, 'Experiences[' + i + ']');
                });
                row.querySelectorAll('[id]').forEach(function (el) {
                    el.id = el.id.replace(/^exp_[^_]+_/, 'exp_' + i + '_');
                });
                row.querySelectorAll('label[for]').forEach(function (el) {
                    el.htmlFor = el.htmlFor.replace(/^exp_[^_]+_/, 'exp_' + i + '_');
                });
                row.querySelectorAll('[data-valmsg-for]').forEach(function (el) {
                    el.setAttribute('data-valmsg-for',
                        el.getAttribute('data-valmsg-for').replace(/^Experiences\[[^\]]*\]/, 'Experiences[' + i + ']'));
                });
            });
        }

        function addRow() {
            if (rows().length >= MAX_ROWS) { return; }
            list.insertAdjacentHTML('beforeend', template.innerHTML.split('__index__').join(String(rows().length)));
            reindex();
            toggleEmpty();
            var added = rows().pop();
            var first = added.querySelector('[data-field="CompanyName"]');
            if (first) { first.focus(); }
        }

        addButton.addEventListener('click', addRow);

        list.addEventListener('click', function (event) {
            var button = event.target.closest('.remove-experience');
            if (!button) { return; }
            button.closest('.experience-row').remove();         // existing rows are deleted on the server when saved
            reindex();
            toggleEmpty();
        });

        function field(row, name) { return row.querySelector('[data-field="' + name + '"]'); }

        function setError(row, name, message) {
            var input = field(row, name);
            input.classList.add('is-invalid');
            var feedback = input.parentElement.querySelector('.client-error');
            feedback.textContent = message;
            return input;
        }

        function clearErrors(row) {
            row.querySelectorAll('.is-invalid').forEach(function (el) { el.classList.remove('is-invalid'); });
            row.querySelectorAll('.client-error').forEach(function (el) { el.textContent = ''; });
            row.querySelectorAll('.server-error').forEach(function (el) { el.textContent = ''; });
        }

        function isoToday() {
            var d = new Date();
            var pad = function (n) { return n < 10 ? '0' + n : '' + n; };
            return d.getFullYear() + '-' + pad(d.getMonth() + 1) + '-' + pad(d.getDate());
        }

        // ISO yyyy-mm-dd strings compare correctly as plain strings.
        function validate() {
            var today = isoToday();
            var firstInvalid = null;

            rows().forEach(function (row) {
                clearErrors(row);
                var bad = [];

                if (!field(row, 'CompanyName').value.trim()) { bad.push(setError(row, 'CompanyName', 'Company name is required.')); }
                if (!field(row, 'Designation').value.trim()) { bad.push(setError(row, 'Designation', 'Designation is required.')); }
                if (!field(row, 'JobDescription').value.trim()) { bad.push(setError(row, 'JobDescription', 'Job description is required.')); }

                var start = field(row, 'StartDate').value;
                var end = field(row, 'EndDate').value;

                if (!start) {
                    bad.push(setError(row, 'StartDate', 'Start date is required.'));
                } else if (start > today) {
                    bad.push(setError(row, 'StartDate', 'Start date cannot be in the future.'));
                } else if (start < '1950-01-01') {
                    bad.push(setError(row, 'StartDate', 'Start date is not valid.'));
                }

                if (end) {
                    if (end > today) {
                        bad.push(setError(row, 'EndDate', 'End date cannot be in the future.'));
                    } else if (start && end < start) {
                        bad.push(setError(row, 'EndDate', 'End date cannot be earlier than the start date.'));
                    }
                }

                if (bad.length && !firstInvalid) { firstInvalid = bad[0]; }
            });

            if (firstInvalid) { firstInvalid.focus(); }
            return !firstInvalid;
        }

        form.addEventListener('submit', function (event) {
            reindex();
            if (!validate()) { event.preventDefault(); }
        });

        reindex();
        toggleEmpty();
    })();
})();
