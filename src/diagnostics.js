const STORAGE_KEY = 'neon-sprint-diagnostics-v1';
const MAX_ENTRIES = 40;
const MAX_TEXT = 1800;

function safeText(value) {
  return String(value ?? 'Unknown error')
    .replace(/https?:\/\/[^\s?]+\?[^\s]*/gi, '[URL]')
    .replace(/[A-Z0-9._%+-]+@[A-Z0-9.-]+\.[A-Z]{2,}/gi, '[EMAIL]')
    .slice(0, MAX_TEXT);
}

function readEntries() {
  try {
    const parsed = JSON.parse(localStorage.getItem(STORAGE_KEY) || '[]');
    return Array.isArray(parsed) ? parsed.slice(-MAX_ENTRIES) : [];
  } catch {
    return [];
  }
}

function record(area, error, extra = '') {
  const entry = {
    time: new Date().toISOString(),
    area: safeText(area || 'app'),
    message: safeText(error?.message || error),
    stack: safeText(error?.stack || ''),
    extra: safeText(extra),
    appVersion: import.meta.env?.VITE_APP_VERSION || 'unknown',
    platform: navigator.userAgent.slice(0, 220),
  };

  try {
    const entries = readEntries();
    entries.push(entry);
    localStorage.setItem(STORAGE_KEY, JSON.stringify(entries.slice(-MAX_ENTRIES)));
  } catch (storageError) {
    console.warn('[NeonDiagnostics] Could not persist report:', storageError);
  }
  console.error('[NeonDiagnostics]', entry);
}

window.addEventListener('error', event => {
  record('window.error', event.error || event.message, event.filename ? event.filename + ':' + event.lineno : '');
});

window.addEventListener('unhandledrejection', event => {
  record('unhandledrejection', event.reason);
});

window.neonDiagnostics = Object.freeze({
  record,
  getReports: readEntries,
  clearReports() {
    try { localStorage.removeItem(STORAGE_KEY); } catch (error) { console.warn(error); }
  },
  downloadReports() {
    const payload = JSON.stringify(readEntries(), null, 2);
    const blob = new Blob([payload], { type: 'application/json' });
    const url = URL.createObjectURL(blob);
    const link = document.createElement('a');
    link.href = url;
    link.download = 'neon-sprint-diagnostics.json';
    link.click();
    setTimeout(() => URL.revokeObjectURL(url), 1000);
  },
});

record('startup', 'Diagnostics initialized');
