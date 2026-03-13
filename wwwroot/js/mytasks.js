// My Tasks page logic (calendar, list, modal)
// Uses only basic JavaScript for maximum compatibility.

(function () {
    'use strict';

    var allTasks = window.initialTasks || [];
    var selectedDate = new Date();
    var calendar = null;

    function getToken() {
        var el = document.querySelector('#taskForm input[name="__RequestVerificationToken"]');
        return el ? el.value : '';
    }

    function formatDateForInput(d) {
        var month = (d.getMonth() + 1).toString().padStart(2, '0');
        var day = d.getDate().toString().padStart(2, '0');
        var hours = d.getHours().toString().padStart(2, '0');
        var mins = d.getMinutes().toString().padStart(2, '0');
        return d.getFullYear() + '-' + month + '-' + day + 'T' + hours + ':' + mins;
    }

    function formatDateDisplay(d) {
        return d.toLocaleDateString('en-US', {
            month: 'long',
            day: 'numeric',
            year: 'numeric'
        });
    }

    function getTasksForDate(date) {
        return allTasks.filter(t => {
            if (!t.DueDate) return false;
            var taskDate = new Date(t.DueDate);
            return taskDate.getFullYear() === date.getFullYear() &&
                taskDate.getMonth() === date.getMonth() &&
                taskDate.getDate() === date.getDate();
        });
    }

    function isTaskDone(task) {
        var s = task.Status || '';
        return s === 'Done' || s === 'Completed';
    }

    function getDueTodayTasks() {
        var now = new Date();
        return allTasks.filter(t => {
            if (!t.DueDate || isTaskDone(t)) return false;
            var taskDate = new Date(t.DueDate);
            // same calendar day AND task is still upcoming
            return taskDate.getFullYear() === now.getFullYear() &&
                taskDate.getMonth() === now.getMonth() &&
                taskDate.getDate() === now.getDate() &&
                taskDate >= now; // ensures future tasks today
        });
    }

    function getPastDueTasks() {
        var now = new Date();
        return allTasks.filter(t => {
            if (!t.DueDate || isTaskDone(t)) return false;
            return new Date(t.DueDate) < now; // all tasks in the past
        });
    }

    function renderReminders() {
        var dueToday = getDueTodayTasks();
        var pastDue = getPastDueTasks();

        var dueTodayEl = document.getElementById('dueTodayReminder');
        var pastDueEl = document.getElementById('pastDueReminder');
        var dueTodayList = document.getElementById('dueTodayList');
        var pastDueList = document.getElementById('pastDueList');

        if (!dueTodayEl || !pastDueEl || !dueTodayList || !pastDueList) return;

        if (dueToday.length > 0) {
            dueTodayEl.style.display = 'block';
            dueTodayList.innerHTML = dueToday.map(function (t) {
                return '<li>' + escapeHtml(t.Title || '') + (t.Priority ? ' <span class="badge priority-badge priority-' + escapeHtml(t.Priority) + '">' + escapeHtml(t.Priority) + '</span>' : '') + '</li>';
            }).join('');
        } else {
            dueTodayEl.style.display = 'none';
        }

        if (pastDue.length > 0) {
            pastDueEl.style.display = 'block';
            pastDueList.innerHTML = pastDue.map(function (t) {
                return '<li>' + escapeHtml(t.Title || '') + ' <span class="text-muted">(' + (t.DueDate ? t.DueDate.substring(0, 10) : '') + ')</span>' + (t.Priority ? ' <span class="badge priority-badge priority-' + escapeHtml(t.Priority) + '">' + escapeHtml(t.Priority) + '</span>' : '') + '</li>';
            }).join('');
        } else {
            pastDueEl.style.display = 'none';
        }
    }

    function showToast(message, isError) {
        var el = document.getElementById('taskToast');
        if (!el) return;
        el.textContent = message;
        el.className = 'task-toast task-toast-show ' + (isError ? 'task-toast-error' : 'task-toast-success');
        clearTimeout(showToast._tid);
        showToast._tid = setTimeout(function () {
            el.className = 'task-toast';
        }, 2500);
    }

    function renderTasksList() {
        renderReminders();

        var tasks = getTasksForDate(selectedDate);
        var listEl = document.getElementById('tasksList');
        var emptyEl = document.getElementById('tasksEmpty');
        if (!listEl || !emptyEl) return;

        listEl.innerHTML = '';

        if (!tasks.length) {
            listEl.style.display = 'none';
            emptyEl.style.display = 'block';
            return;
        }

        listEl.style.display = 'block';
        emptyEl.style.display = 'none';

        tasks.forEach(function (task) {
            var isDone = isTaskDone(task);
            var item = document.createElement('div');
            item.className = 'list-group-item d-flex align-items-center gap-3 task-item' +
                (isDone ? ' task-completed' : '');

            var html = '';
            html += '<input type="checkbox" class="form-check-input task-checkbox"';
            if (isDone) {
                html += ' checked="checked"';
            }
            html += ' data-id="' + task.Id + '" />';

            html += '<div class="flex-grow-1">';
            html += '<div class="fw-semibold task-title">' + escapeHtml(task.Title || '') + '</div>';
            if (task.Description) {
                html += '<small class="text-muted task-desc">' + escapeHtml(task.Description) + '</small>';
            }
            if (task.Priority) {
                html += ' <span class="badge priority-badge priority-' + escapeHtml(task.Priority) + '">' + escapeHtml(task.Priority) + '</span>';
            }
            html += '</div>';

            html += '<div class="d-flex gap-1 flex-shrink-0">';
            html += '<span class="text-muted small">' + escapeHtml(task.Status || '') + '</span>';
            html += '<button type="button" class="btn btn-sm btn-outline-primary btn-edit" data-id="' + task.Id + '">Edit</button>';
            html += '<button type="button" class="btn btn-sm btn-outline-danger btn-delete" data-id="' + task.Id + '">Delete</button>';
            html += '</div>';

            item.innerHTML = html;
            listEl.appendChild(item);
        });

        // Wire up events
        var checkboxes = listEl.querySelectorAll('.task-checkbox');
        for (var i = 0; i < checkboxes.length; i++) {
            checkboxes[i].addEventListener('change', onToggleStatus);
        }
        var editButtons = listEl.querySelectorAll('.btn-edit');
        for (var j = 0; j < editButtons.length; j++) {
            editButtons[j].addEventListener('click', onEditTask);
        }
        var deleteButtons = listEl.querySelectorAll('.btn-delete');
        for (var k = 0; k < deleteButtons.length; k++) {
            deleteButtons[k].addEventListener('click', onDeleteTask);
        }
    }

    function escapeHtml(str) {
        var div = document.createElement('div');
        div.textContent = str;
        return div.innerHTML;
    }

    function openModal(mode, task) {
        var backdrop = document.getElementById('taskModalBackdrop');
        var modal = document.getElementById('taskModal');
        if (!backdrop || !modal) return;

        backdrop.style.display = 'block';
        modal.style.display = 'flex';
        document.body.classList.add('modal-open');

        var titleEl = document.getElementById('modalTitle');
        var idEl = document.getElementById('taskId');
        var titleInput = document.getElementById('taskTitle');
        var descInput = document.getElementById('taskDescription');
        var dateInput = document.getElementById('taskDueDate');
        var statusSelect = document.getElementById('taskStatus');
        var prioritySelect = document.getElementById('taskPriority');

        if (mode === 'edit' && task) {
            if (titleEl) titleEl.textContent = 'Edit Task';
            if (idEl) idEl.value = task.Id;
            if (titleInput) titleInput.value = task.Title || '';
            if (descInput) descInput.value = task.Description || '';
            if (dateInput && task.DueDate) {
                var d = new Date(task.DueDate);
                var local = d.getFullYear() + '-' +
                            String(d.getMonth()+1).padStart(2,'0') + '-' +
                            String(d.getDate()).padStart(2,'0') + 'T' +
                            String(d.getHours()).padStart(2,'0') + ':' +
                            String(d.getMinutes()).padStart(2,'0');
                dateInput.value = local;
            }
            if (statusSelect) statusSelect.value = (task.Status === 'Pending' ? 'To Do' : task.Status === 'Completed' ? 'Done' : task.Status) || 'To Do';
            if (prioritySelect) prioritySelect.value = task.Priority || 'Medium';
        } else {
            if (titleEl) titleEl.textContent = 'Add Task';
            if (idEl) idEl.value = '';
            var form = document.getElementById('taskForm');
            if (form) form.reset();
            if (dateInput) dateInput.value = formatDateForInput(selectedDate);
            if (statusSelect) statusSelect.value = 'To Do';
            if (prioritySelect) prioritySelect.value = 'Medium';
        }
    }

    function closeModal() {
        var backdrop = document.getElementById('taskModalBackdrop');
        var modal = document.getElementById('taskModal');
        if (backdrop) backdrop.style.display = 'none';
        if (modal) modal.style.display = 'none';
        document.body.classList.remove('modal-open');
    }

    function refreshCalendarEvents() {
        if (!calendar) return;
        calendar.removeAllEvents();
        allTasks.forEach(function (t) {
            calendar.addEvent({
                title: t.Title,
                start: t.DueDate,
                id: String(t.Id)
            });
        });
    }

    async function onToggleStatus(e) {
        var id = parseInt(e.target.getAttribute('data-id'), 10);
        if (!id) return;

        try {
            var fd = new FormData();
            fd.append('id', id);
            fd.append('__RequestVerificationToken', getToken());

            var res = await fetch('/Tasks/ToggleStatus', {
                method: 'POST',
                body: fd,
                headers: { 'X-Requested-With': 'XMLHttpRequest' }
            });
            var data = await res.json();
            if (data && data.success) {
                var t = allTasks.find(function (x) { return x.Id === id; });
                if (t) {
                    t.Status = data.status;
                }
                renderTasksList();
            }
        } catch (err) {
            console.error(err);
            showToast('Could not update status.', true);
        }
    }

    async function onDeleteTask(e) {
        var id = parseInt(e.currentTarget.getAttribute('data-id'), 10);
        if (!id) return;
        if (!confirm('Delete this task?')) return;

        try {
            var fd = new FormData();
            fd.append('id', id);
            fd.append('__RequestVerificationToken', getToken());

            var res = await fetch('/Tasks/Delete', {
                method: 'POST',
                body: fd,
                headers: { 'X-Requested-With': 'XMLHttpRequest' }
            });
            var data = await res.json();
            if (data && data.success) {
                allTasks = allTasks.filter(function (t) { return t.Id !== id; });
                refreshCalendarEvents();
                renderTasksList();
                showToast('Task deleted.', false);
            }
        } catch (err) {
            console.error(err);
            showToast('Could not delete task.', true);
        }
    }

    function onEditTask(e) {
        var id = parseInt(e.currentTarget.getAttribute('data-id'), 10);
        if (!id) return;
        var task = allTasks.find(function (t) { return t.Id === id; });
        if (task) {
            openModal('edit', task);
        }
    }

    async function onSubmitForm(e) {
        e.preventDefault();
        var form = document.getElementById('taskForm');
        if (!form) return;

        var idEl = document.getElementById('taskId');
        var id = idEl ? idEl.value : '';
        var isEdit = !!id;

        try {
            var fd = new FormData(form);
            fd.append('__RequestVerificationToken', getToken());
            if (!isEdit) {
                fd.delete('Id');
            }

            var url = isEdit ? '/Tasks/Edit' : '/Tasks/Create';
            var res = await fetch(url, {
                method: 'POST',
                body: fd,
                headers: { 'X-Requested-With': 'XMLHttpRequest' }
            });
            var data = await res.json();
            if (data && data.success && data.task) {
                var t = data.task;
                // Server returns camelCase (id, title, dueDate); support both for compatibility
                var rawId = t.Id !== undefined ? t.Id : t.id;
                var rawDue = t.DueDate !== undefined ? t.DueDate : t.dueDate;

                var newTask = {
                    Id: parseInt(rawId, 10),
                    Title: (t.Title !== undefined ? t.Title : t.title) || '',
                    Description: (t.Description !== undefined ? t.Description : t.description) || '',
                    DueDate: rawDue ? String(rawDue) : '', // keep full datetime string
                    Status: (t.Status !== undefined ? t.Status : t.status) || 'To Do',
                    Priority: (t.Priority !== undefined ? t.Priority : t.priority) || 'Medium'
                };

                if (isEdit) {
                    var idx = allTasks.findIndex(function (x) { return x.Id === newTask.Id; });
                    if (idx >= 0) {
                        allTasks[idx] = newTask;
                    }
                } else {
                    allTasks.push(newTask);
                }

                // Show the day that contains the new/updated task so it appears in the list
                if (newTask.DueDate) {
                    var parts = newTask.DueDate.split('-');
                    if (parts.length === 3) {
                        selectedDate = new Date(
                            parseInt(parts[0], 10),
                            parseInt(parts[1], 10) - 1,
                            parseInt(parts[2], 10)
                        );
                        var lbl = document.getElementById('selectedDateText');
                        if (lbl) {
                            lbl.textContent = formatDateDisplay(selectedDate);
                        }
                    }
                }

                refreshCalendarEvents();
                renderTasksList();
                closeModal();
                showToast('Task saved successfully!', false);
            } else if (data && data.errors && data.errors.length) {
                showToast(data.errors.join(' '), true);
            } else {
                showToast('Something went wrong. Please try again.', true);
            }
        } catch (err) {
            console.error(err);
            showToast('Could not save task.', true);
        }
    }

    function init() {
        var calendarEl = document.getElementById('calendar');
        // Normalise initial tasks (ensure DueDate is yyyy-MM-dd string, Status and Priority)
        allTasks = (allTasks || []).map(function (t) {
            var d = t.DueDate;
            // no splitting: keep full ISO string
            var s = t.Status || '';
            if (s === 'Pending') s = 'To Do';
            if (s === 'Completed') s = 'Done';
            return {
                Id: t.Id,
                Title: t.Title,
                Description: t.Description,
                DueDate: d, // keep time!
                Status: s,
                Priority: t.Priority || 'Medium'
            };
        });

        if (calendarEl && window.FullCalendar && FullCalendar.Calendar) {
            calendar = new FullCalendar.Calendar(calendarEl, {
                initialView: 'dayGridMonth',
                initialDate: selectedDate,
                events: allTasks.map(function (t) {
                    return { title: t.Title, start: t.DueDate, id: String(t.Id) };
                }),
                dateClick: function (info) {
                    selectedDate = info.date;
                    var lbl = document.getElementById('selectedDateText');
                    if (lbl) {
                        lbl.textContent = formatDateDisplay(selectedDate);
                    }
                    renderTasksList();
                }
            });
            calendar.render();
        }

        var addBtn = document.getElementById('btnAddTask');
        if (addBtn) addBtn.addEventListener('click', function () { openModal('add'); });

        var cancelBtn = document.getElementById('btnCancelTask');
        if (cancelBtn) cancelBtn.addEventListener('click', closeModal);

        var backdrop = document.getElementById('taskModalBackdrop');
        if (backdrop) backdrop.addEventListener('click', closeModal);

        var form = document.getElementById('taskForm');
        if (form) form.addEventListener('submit', onSubmitForm);

        // Initial render
        renderTasksList();
    }

    if (document.readyState === 'loading') {
        document.addEventListener('DOMContentLoaded', init);
    } else {
        init();
    }
})();

