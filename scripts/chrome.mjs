// Finds a Chrome or Chromium to run headless: CHROME_BIN, one on the PATH, or
// the usual place on Windows and macOS (Edge is Chromium too). Null when there is none.
import { execFileSync } from 'node:child_process';
import { existsSync } from 'node:fs';

const NAMES = ['google-chrome', 'google-chrome-stable', 'chromium', 'chromium-browser'];
const PLACES = [
  ...['ProgramFiles', 'ProgramFiles(x86)', 'LOCALAPPDATA'].flatMap((k) => (process.env[k]
    ? [`${process.env[k]}/Google/Chrome/Application/chrome.exe`, `${process.env[k]}/Microsoft/Edge/Application/msedge.exe`] : [])),
  '/Applications/Google Chrome.app/Contents/MacOS/Google Chrome',
  '/Applications/Chromium.app/Contents/MacOS/Chromium',
];

const onPath = (name) => {
  try { execFileSync(process.platform === 'win32' ? 'where' : 'which', [name], { stdio: 'ignore' }); return true; } catch { return false; }
};

export const findChrome = () => process.env.CHROME_BIN || NAMES.find(onPath) || PLACES.find((p) => existsSync(p)) || null;
