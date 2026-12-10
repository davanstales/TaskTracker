const taskList = document.querySelector("#taskList");
const searchInput = document.querySelector("#searchInput");
const dialog = document.querySelector("#taskDialog");
const form = document.querySelector("#taskForm");
const formError = document.querySelector("#formError");
const themeToggle = document.querySelector("#themeToggle");

let tasks = [];
let activeFilter = "all";
let searchTimer;

function updateThemeControl() {
  const isDark = document.documentElement.dataset.theme === "dark";
  themeToggle.setAttribute("aria-pressed", String(isDark));
  themeToggle.setAttribute("aria-label", `Switch to ${isDark ? "light" : "dark"} mode`);
  document.querySelector("#themeIcon").textContent = isDark ? "☀" : "☾";
  document.querySelector("#themeLabel").textContent = isDark ? "Light mode" : "Dark mode";
}

themeToggle.addEventListener("click", () => {
  const nextTheme = document.documentElement.dataset.theme === "dark" ? "light" : "dark";
  document.documentElement.dataset.theme = nextTheme;
  localStorage.setItem("taskit-theme", nextTheme);
  updateThemeControl();
});
updateThemeControl();

async function api(path, options = {}) {
  const response = await fetch(path, {
    ...options,
    headers: options.body ? { "Content-Type": "application/json", ...options.headers } : options.headers
  });
  if (!response.ok) {
    const body = await response.json().catch(() => ({}));
    throw new Error(body.error || "Something went wrong.");
  }
  if (response.status === 204) return null;
  return response.json();
}

async function loadTasks() {
  const search = searchInput.value.trim();
  tasks = await api(`/api/tasks${search ? `?search=${encodeURIComponent(search)}` : ""}`);
  render();
}

function render() {
  const visible = tasks.filter(task => {
    if (activeFilter === "todo") return !task.isCompleted;
    if (activeFilter === "completed") return task.isCompleted;
    return true;
  });
  const todoCount = tasks.filter(task => !task.isCompleted).length;
  const completedCount = tasks.length - todoCount;
  const progress = tasks.length ? Math.round((completedCount / tasks.length) * 100) : 0;

  document.querySelector("#allCount").textContent = tasks.length;
  document.querySelector("#todoCount").textContent = todoCount;
  document.querySelector("#completedCount").textContent = completedCount;
  document.querySelector("#openStat").textContent = todoCount;
  document.querySelector("#doneStat").textContent = completedCount;
  document.querySelector("#progressStat").textContent = progress;
  document.querySelector("#progressBar").style.width = `${progress}%`;
  document.querySelector("#summary").textContent =
    `${visible.length} ${visible.length === 1 ? "task" : "tasks"}`;

  if (!visible.length) {
    taskList.innerHTML = `
      <div class="empty-state">
        <div><strong>No tasks found</strong>Try a different filter or add a new task.</div>
      </div>`;
    return;
  }

  taskList.innerHTML = visible.map(task => {
    const due = task.dueDate
      ? new Intl.DateTimeFormat("en", { month: "short", day: "numeric" })
          .format(new Date(`${task.dueDate}T12:00:00`))
      : "No due date";
    const overdue = task.dueDate && !task.isCompleted &&
      new Date(`${task.dueDate}T23:59:59`) < new Date();

    return `
      <article class="task-card ${task.isCompleted ? "completed" : ""}" data-id="${task.id}">
        <button class="check-button" data-action="toggle" aria-label="${task.isCompleted ? "Reopen" : "Complete"} task">
          ${task.isCompleted ? "✓" : ""}
        </button>
        <div class="task-info">
          <span class="task-title">${escapeHtml(task.title)}</span>
          <div class="task-meta">
            <span class="due-date ${overdue ? "overdue" : ""}">${overdue ? "Overdue · " : ""}${due}</span>
            <span class="priority priority-${task.priority.toLowerCase()}">
              <span class="priority-dot"></span>${task.priority}
            </span>
          </div>
        </div>
        <div></div>
        <div class="task-actions">
          <button class="icon-button" data-action="menu" aria-label="Edit task">•••</button>
        </div>
      </article>`;
  }).join("");
}

document.querySelector("#todayLabel").textContent =
  new Intl.DateTimeFormat("en", { weekday: "long", month: "long", day: "numeric" })
    .format(new Date()).toUpperCase();

function escapeHtml(value) {
  const span = document.createElement("span");
  span.textContent = value;
  return span.innerHTML;
}

function openDialog(task = null) {
  form.reset();
  formError.textContent = "";
  document.querySelector("#taskId").value = task?.id || "";
  document.querySelector("#dialogTitle").textContent = task ? "Edit task" : "Add a task";
  document.querySelector("#taskTitle").value = task?.title || "";
  document.querySelector("#taskDueDate").value = task?.dueDate || "";
  document.querySelector("#taskPriority").value = task?.priority || "Medium";
  document.querySelector("#deleteTask").hidden = !task;
  dialog.showModal();
  document.querySelector("#taskTitle").focus();
}

document.querySelector("#addTaskButton").addEventListener("click", () => openDialog());
document.querySelector("#closeDialog").addEventListener("click", () => dialog.close());
document.querySelector("#cancelDialog").addEventListener("click", () => dialog.close());
document.querySelector("#deleteTask").addEventListener("click", async () => {
  const id = document.querySelector("#taskId").value;
  if (!id || !confirm("Delete this task?")) return;
  try {
    await api(`/api/tasks/${id}`, { method: "DELETE" });
    dialog.close();
    await loadTasks();
  } catch (error) {
    formError.textContent = error.message;
  }
});

form.addEventListener("submit", async event => {
  event.preventEvent?.();
  event.preventDefault();
  formError.textContent = "";
  const id = document.querySelector("#taskId").value;
  const payload = {
    title: document.querySelector("#taskTitle").value,
    dueDate: document.querySelector("#taskDueDate").value || null,
    priority: document.querySelector("#taskPriority").value
  };

  try {
    if (id) await api(`/api/tasks/${id}`, { method: "PUT", body: JSON.stringify(payload) });
    else await api("/api/tasks", { method: "POST", body: JSON.stringify(payload) });
    dialog.close();
    await loadTasks();
  } catch (error) {
    formError.textContent = error.message;
  }
});

taskList.addEventListener("click", async event => {
  const button = event.target.closest("[data-action]");
  if (!button) return;
  const card = button.closest(".task-card");
  const id = Number(card.dataset.id);
  const task = tasks.find(item => item.id === id);

  if (button.dataset.action === "toggle") {
    await api(`/api/tasks/${id}/toggle`, { method: "PATCH" });
    await loadTasks();
  }
  if (button.dataset.action === "menu") {
    openDialog(task);
  }
});

taskList.addEventListener("dblclick", event => {
  const card = event.target.closest(".task-card");
  if (!card) return;
  const task = tasks.find(item => item.id === Number(card.dataset.id));
  if (task) openDialog(task);
});

taskList.addEventListener("contextmenu", event => {
  const card = event.target.closest(".task-card");
  if (card) event.preventDefault();
});

document.querySelectorAll(".nav-item").forEach(button => {
  button.addEventListener("click", () => {
    document.querySelectorAll(".nav-item").forEach(item => item.classList.remove("active"));
    button.classList.add("active");
    activeFilter = button.dataset.filter;
    document.querySelector("#viewTitle").textContent = {
      all: "All tasks",
      todo: "To do",
      completed: "Completed"
    }[activeFilter];
    render();
  });
});

searchInput.addEventListener("input", () => {
  clearTimeout(searchTimer);
  searchTimer = setTimeout(loadTasks, 180);
});

document.querySelector("#clearCompleted").addEventListener("click", async () => {
  if (!tasks.some(task => task.isCompleted)) return;
  if (!confirm("Clear all completed tasks?")) return;
  await api("/api/tasks/completed", { method: "DELETE" });
  await loadTasks();
});

loadTasks().catch(error => {
  taskList.innerHTML = `<div class="empty-state"><div><strong>Could not load tasks</strong>${escapeHtml(error.message)}</div></div>`;
});
