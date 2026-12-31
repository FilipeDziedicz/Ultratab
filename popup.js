import { loadApps, saveApps } from "./storage.js";
import { validateLocalAddress } from "./url.js";

const form = document.getElementById("add-form");
const nameInput = document.getElementById("name");
const addressInput = document.getElementById("address");
const errorEl = document.getElementById("error");
const emptyEl = document.getElementById("empty");
const listEl = document.getElementById("app-list");

function showError(message) {
  errorEl.hidden = !message;
  errorEl.textContent = message || "";
}

function newId() {
  if (crypto.randomUUID) {
    return crypto.randomUUID();
  }
  return `app-${Date.now()}-${Math.random().toString(16).slice(2)}`;
}

function render(apps) {
  listEl.replaceChildren();
  emptyEl.hidden = apps.length > 0;

  for (const app of apps) {
    const item = document.createElement("li");
    item.className = "app";
    item.dataset.id = app.id;

    const name = document.createElement("p");
    name.className = "app-name";
    name.textContent = app.name;

    const url = document.createElement("p");
    url.className = "app-url";
    url.textContent = app.url;

    const actions = document.createElement("div");
    actions.className = "actions";

    const openBtn = document.createElement("button");
    openBtn.type = "button";
    openBtn.className = "secondary";
    openBtn.textContent = "Open";
    openBtn.addEventListener("click", () => openApp(app));

    const removeBtn = document.createElement("button");
    removeBtn.type = "button";
    removeBtn.className = "danger";
    removeBtn.textContent = "Remove";
    removeBtn.addEventListener("click", () => removeApp(app.id));

    actions.append(openBtn, removeBtn);
    item.append(name, url, actions);
    listEl.append(item);
  }
}

async function refresh() {
  render(await loadApps());
}

async function openApp(app) {
  const checked = validateLocalAddress(app.url);
  if (!checked.ok) {
    showError(checked.error);
    return;
  }
  await chrome.tabs.create({ url: checked.url, active: true });
  window.close();
}

async function removeApp(id) {
  const apps = await loadApps();
  await saveApps(apps.filter((app) => app.id !== id));
  showError("");
  await refresh();
}

form.addEventListener("submit", async (event) => {
  event.preventDefault();
  showError("");

  const name = nameInput.value.trim();
  if (!name) {
    showError("Enter a name for this app.");
    nameInput.focus();
    return;
  }

  const checked = validateLocalAddress(addressInput.value);
  if (!checked.ok) {
    showError(checked.error);
    addressInput.focus();
    return;
  }

  const apps = await loadApps();
  if (apps.some((app) => app.url === checked.url)) {
    showError("That address is already saved.");
    addressInput.focus();
    return;
  }

  apps.push({ id: newId(), name, url: checked.url });
  await saveApps(apps);
  form.reset();
  nameInput.focus();
  await refresh();
});

refresh().catch((error) => {
  showError(error instanceof Error ? error.message : "Could not load saved apps.");
});
