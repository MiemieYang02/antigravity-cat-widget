/**
 * @fileoverview Antigravity Cat Widget Sidecar Backend (`cat-widget`).
 * Zero external npm dependencies · Zero LLM context token overhead.
 */

import { spawn, execFileSync } from 'node:child_process';
import { existsSync, mkdirSync, readdirSync, readFileSync, statSync, unlinkSync, writeFileSync } from 'node:fs';
import { homedir } from 'node:os';
import { dirname, extname, join, resolve } from 'node:path';
import { fileURLToPath } from 'node:url';
import { Response, SidecarApp } from 'sidecar_sdk';

const __dirname = dirname(fileURLToPath(import.meta.url));
const PLUGIN_ROOT = resolve(__dirname, '..', '..');
const ASSETS_DIR = join(PLUGIN_ROOT, 'assets');

const DEFAULT_DATA_DIR = join(
  homedir(),
  '.gemini',
  'antigravity',
  'sidecar_data',
  'cat-widget',
  'cat',
  'data'
);
const DATA_DIR = process.env.ANTIGRAVITY_EXECUTABLE_DATA_DIR || DEFAULT_DATA_DIR;
mkdirSync(DATA_DIR, { recursive: true });

const SETTINGS_PATH = join(DATA_DIR, 'settings.json');
const COMMAND_PATH = join(DATA_DIR, 'command.json');
const DESKTOP_STATE_PATH = join(DATA_DIR, 'desktop-state.json');
const FALLBACK_SNAPSHOT_PATH = join(DATA_DIR, 'fallback-snapshot.json');
const USAGE_MONITOR_SNAPSHOT_PATH = join(
  homedir(),
  '.gemini',
  'antigravity',
  'sidecar_data',
  'usage-monitor',
  'panel',
  'data',
  'cli-status-snapshot.json'
);

const DEFAULT_SETTINGS = {
  lang: Intl.DateTimeFormat().resolvedOptions().locale.toLowerCase().startsWith('zh') ? 'zh' : 'en',
  desktopVisible: true,
  skin: 'gemini-maid',
  customImagePath: '',
  sizeLevel: 8,
  soundEnabled: true,
  soundSet: 'duck',
  pressVolume: 85,
  turnEndAlert: true,
  turnEndSound: true,
  turnEndAudio: 'minecraft-exp-orb.wav',
  turnEndVolume: 85,
  bubbleOn: true,
  alwaysShowBubble: false,
  bubbleAutoCloseSec: 5,
  snapEnabled: true,
  snapRangeLevel: 6,
  boundMode: 'window',
  topSnapEnabled: false,
  hideMenuBtn: false,
  anchorH: 'right',
  anchorV: 'bottom',
  posX: -99999,
  posY: -99999,
  nickname: '老大',
};

function readJsonSafe(filePath, fallback = null) {
  try {
    if (!existsSync(filePath)) return fallback;
    const raw = readFileSync(filePath, 'utf-8').replace(/^\uFEFF/, '');
    return JSON.parse(raw);
  } catch {
    return fallback;
  }
}

function writeJsonSafe(filePath, obj) {
  writeFileSync(filePath, JSON.stringify(obj, null, 2), 'utf-8');
}

function getSettings() {
  const disk = readJsonSafe(SETTINGS_PATH, {});
  const merged = { ...DEFAULT_SETTINGS, ...(disk && typeof disk === 'object' ? disk : {}) };
  if (!['gemini-maid', 'custom'].includes(merged.skin)) {
    merged.skin = 'gemini-maid';
  }
  return merged;
}

function saveSettings(patch) {
  const next = { ...getSettings(), ...(patch && typeof patch === 'object' ? patch : {}) };
  writeJsonSafe(SETTINGS_PATH, next);
  return next;
}

let catProc = null;

function ensureCompiledExe() {
  if (process.platform !== 'win32') return null;
  const csPath = join(__dirname, 'CatFloat.cs');
  if (!existsSync(csPath)) return null;

  const csMtime = Math.floor(statSync(csPath).mtimeMs);
  const exeName = `cat-float-${csMtime}.exe`;
  const exePath = join(DATA_DIR, exeName);

  try {
    for (const f of readdirSync(DATA_DIR)) {
      if ((f.startsWith('cat-float') || f.startsWith('whale-float')) && f.endsWith('.exe') && f !== exeName) {
        try { unlinkSync(join(DATA_DIR, f)); } catch {}
      }
    }
  } catch {}

  if (existsSync(exePath)) return exePath;

  const netDir = 'C:\\Windows\\Microsoft.NET\\Framework64\\v4.0.30319';
  const cscPath = join(netDir, 'csc.exe');
  const wpfDir = join(netDir, 'WPF');
  if (!existsSync(cscPath)) return null;

  try {
    execFileSync(
      cscPath,
      [
        '/nologo',
        '/target:winexe',
        '/optimize+',
        `/out:${exePath}`,
        `/r:${join(wpfDir, 'PresentationCore.dll')}`,
        `/r:${join(wpfDir, 'PresentationFramework.dll')}`,
        `/r:${join(wpfDir, 'WindowsBase.dll')}`,
        `/r:${join(netDir, 'System.Xaml.dll')}`,
        `/r:${join(netDir, 'System.Web.Extensions.dll')}`,
        `/r:${join(netDir, 'System.Windows.Forms.dll')}`,
        `/r:${join(netDir, 'System.Drawing.dll')}`,
        csPath,
      ],
      { stdio: 'pipe', windowsHide: true }
    );
    return exePath;
  } catch (err) {
    console.error('[cat-widget] Compile error:', err.message);
    return null;
  }
}

function isProcessAlive(pid) {
  if (!Number.isInteger(pid) || pid <= 0) return false;
  try {
    process.kill(pid, 0);
    return true;
  } catch {
    return false;
  }
}

function isCatFloatProcess(pid) {
  if (!isProcessAlive(pid)) return false;
  if (process.platform !== 'win32') return true;
  const tasklistPath = process.env.SystemRoot
    ? join(process.env.SystemRoot, 'System32', 'tasklist.exe')
    : 'tasklist.exe';
  try {
    const out = execFileSync(
      tasklistPath,
      ['/FI', `PID eq ${pid}`, '/FO', 'CSV', '/NH'],
      { encoding: 'utf-8', windowsHide: true, timeout: 3000, stdio: ['ignore', 'pipe', 'ignore'] }
    ).trim();
    return /^"(?:cat-float|whale-float)[^"]*\.exe",/i.test(out);
  } catch (err) {
    if (err && err.code === 'ENOENT') return true;
    return false;
  }
}

function isDesktopCatRunning() {
  if (catProc && catProc.exitCode === null && !catProc.killed) return true;
  const st = readJsonSafe(DESKTOP_STATE_PATH, null);
  if (!st || !Number.isInteger(st.pid)) return false;
  if (isCatFloatProcess(st.pid)) return true;
  try { unlinkSync(DESKTOP_STATE_PATH); } catch {}
  return false;
}

function launchDesktopCatIfNeeded() {
  if (process.platform !== 'win32') return false;
  if (isDesktopCatRunning()) return true;
  const exePath = ensureCompiledExe();
  if (!exePath) return false;

  try {
    const child = spawn(exePath, [PLUGIN_ROOT, DATA_DIR], {
      cwd: DATA_DIR,
      windowsHide: false,
      stdio: 'ignore',
    });
    catProc = child;
    child.on('exit', () => {
      if (catProc === child) catProc = null;
    });
    child.unref();
    return true;
  } catch {
    return false;
  }
}

function sendDesktopCommand(cmdObj) {
  writeJsonSafe(COMMAND_PATH, { ...cmdObj, ts: Date.now() });
  if (cmdObj.action === 'show' || cmdObj.action === 'reset_pos') {
    launchDesktopCatIfNeeded();
  }
}

async function pollStandaloneFallback() {
  if (existsSync(USAGE_MONITOR_SNAPSHOT_PATH)) return;
  const lsAddr = process.env.ANTIGRAVITY_LS_ADDRESS;
  const csrf = process.env.ANTIGRAVITY_CSRF_TOKEN;
  if (!lsAddr || !csrf) return;
  try {
    const res = await fetch(`http://${lsAddr}/product.v1.ConversationService/ListConversations`, {
      method: 'POST',
      headers: {
        'Content-Type': 'application/json',
        'Connect-Protocol-Version': '1',
        'x-antigravity-csrf-token': csrf,
      },
      body: JSON.stringify({ pageSize: 15, includeArchived: false }),
    });
    if (!res.ok) return;
    const data = await res.json();
    const convs = Array.isArray(data.conversations) ? data.conversations : [];
    const runningCount = convs.filter((c) => c?.state?.runState === 'RUN_STATE_RUNNING').length;
    writeJsonSafe(FALLBACK_SNAPSHOT_PATH, {
      updatedAtMs: Date.now(),
      runningCount,
      hasWaiting: false,
      quotas: {
        activePool: { poolLabel: 'Gemini', remainingPct: 100, weeklyRemainingPct: 100, resetTime: null },
      },
      activeConversation: { isRunning: runningCount > 0, usedPct: 0, latestTokPerSec: 0, sessionCostUsd: 0 },
    });
  } catch {}
}

function getLiveSnapshot() {
  const snap = readJsonSafe(USAGE_MONITOR_SNAPSHOT_PATH, null);
  if (snap) return { source: 'usage-monitor', ...snap };
  const fb = readJsonSafe(FALLBACK_SNAPSHOT_PATH, null);
  if (fb) return { source: 'standalone', ...fb };
  return { source: 'none', runningCount: 0, quotas: null, activeConversation: null };
}

const MIME_MAP = {
  '.png': 'image/png',
  '.jpg': 'image/jpeg',
  '.mp3': 'audio/mpeg',
  '.wav': 'audio/wav',
};
const NO_STORE = { 'Cache-Control': 'no-store, no-cache, must-revalidate' };

const app = new SidecarApp();

app.page('/', async () => {
  const html = readFileSync(join(__dirname, 'index.html'), 'utf-8');
  return new Response(html, { contentType: 'text/html; charset=utf-8', headers: NO_STORE });
});

const ASSET_FILES = [
  'gemini-maid.png',
  'banner.jpg',
  'Ya1.mp3',
  'Ya2.mp3',
  'D1.mp3',
  'D2.mp3',
  'minecraft-exp-orb.wav',
  'task-end-a.wav',
  'cost-default.wav',
  'approve-default.wav',
];

for (const file of ASSET_FILES) {
  app.page(`/assets/${file}`, async () => {
    const p = join(ASSETS_DIR, file);
    if (!existsSync(p)) return new Response('Not found', { status: 404 });
    const ext = extname(file).toLowerCase();
    return new Response(readFileSync(p), {
      contentType: MIME_MAP[ext] || 'application/octet-stream',
      headers: NO_STORE,
    });
  });
}

app.api('/api/state', async () => ({
  platform: process.platform,
  settings: getSettings(),
  desktopRunning: isDesktopCatRunning(),
  snapshot: getLiveSnapshot(),
}), 'GET');

app.api('/api/settings', async (data) => {
  const next = saveSettings(data);
  if (next.desktopVisible) launchDesktopCatIfNeeded();
  return { ok: true, settings: next };
}, 'POST');

app.api('/api/command', async (data) => {
  if (data && data.action) {
    if (data.action === 'show') saveSettings({ desktopVisible: true });
    if (data.action === 'hide') saveSettings({ desktopVisible: false });
    sendDesktopCommand(data);
  }
  return { ok: true, desktopRunning: isDesktopCatRunning() };
}, 'POST');

await app.run();

const initSettings = saveSettings({});
if (initSettings.desktopVisible) {
  launchDesktopCatIfNeeded();
}

const pollTimer = setInterval(() => {
  void pollStandaloneFallback();
  const s = getSettings();
  if (s.desktopVisible && !isDesktopCatRunning()) launchDesktopCatIfNeeded();
}, 3000);
pollTimer.unref?.();

function shutdownCleanly() {
  try {
    sendDesktopCommand({ action: 'quit' });
    if (catProc && !catProc.killed) catProc.kill();
  } catch {}
  process.exit(0);
}
process.once('SIGTERM', shutdownCleanly);
process.once('SIGINT', shutdownCleanly);
