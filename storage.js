const STORAGE_KEY = "apps";

function isApp(value) {
  return (
    value &&
    typeof value === "object" &&
    typeof value.id === "string" &&
    typeof value.name === "string" &&
    typeof value.url === "string"
  );
}

export async function loadApps() {
  const data = await chrome.storage.local.get({ [STORAGE_KEY]: [] });
  const apps = data[STORAGE_KEY];
  return Array.isArray(apps) ? apps.filter(isApp) : [];
}

export async function saveApps(apps) {
  await chrome.storage.local.set({ [STORAGE_KEY]: apps });
}
