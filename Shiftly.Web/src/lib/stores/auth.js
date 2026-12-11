import { writable } from 'svelte/store';

const STORAGE_KEY = 'shiftly_web_auth';

function loadInitialUser() {
  try {
    const raw = localStorage.getItem(STORAGE_KEY);
    return raw ? JSON.parse(raw) : null;
  } catch {
    return null;
  }
}

export const currentUser = writable(loadInitialUser());

currentUser.subscribe((value) => {
  try {
    if (value) {
      localStorage.setItem(STORAGE_KEY, JSON.stringify(value));
    } else {
      localStorage.removeItem(STORAGE_KEY);
    }
  } catch {
    // Ignore storage errors in restricted environments
  }
});

export function setAuthUser(user) {
  currentUser.set(user);
}

export function clearAuthUser() {
  currentUser.set(null);
}
