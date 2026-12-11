import { get } from 'svelte/store';
import { currentUser } from '../stores/auth.js';

const API_BASE = 'http://localhost:5148/api';

export class ApiError extends Error {
  constructor(status, message) {
    super(message);
    this.status = status;
  }
}

async function apiFetch(path, options = {}) {
  const user = get(currentUser);
  const headers = {
    'Content-Type': 'application/json',
    ...(options.headers || {})
  };

  if (user && user.token) {
    headers['Authorization'] = `Bearer ${user.token}`;
  }

  const response = await fetch(`${API_BASE}${path}`, {
    ...options,
    headers
  });

  const text = await response.text();
  let parsed = null;
  try {
    parsed = text ? JSON.parse(text) : null;
  } catch {
    parsed = text;
  }

  if (!response.ok) {
    const rawMsg =
      typeof parsed === 'string'
        ? parsed
        : parsed?.message || parsed?.title || text || response.statusText;

    const cleanMsg = String(rawMsg).replace(/^"|"$/g, '').trim();
    const prefix =
      response.status === 401
        ? '401 Unauthorized'
        : response.status === 403
          ? '403 Forbidden'
          : `שגיאה ${response.status}`;

    const fullMsg = cleanMsg.startsWith(String(response.status))
      ? cleanMsg
      : `${prefix}: ${cleanMsg || 'הפעולה נדחתה על ידי השרת.'}`;

    throw new ApiError(response.status, fullMsg);
  }

  return parsed;
}

export const api = {
  login: (username, password) =>
    apiFetch('/Auth/login', {
      method: 'POST',
      body: JSON.stringify({ username, password })
    }),

  register: (dto) =>
    apiFetch('/Auth/register', {
      method: 'POST',
      body: JSON.stringify(dto)
    }),

  getAvailabilities: () => apiFetch('/availabilities/branch'),

  submitAvailability: (dto) =>
    apiFetch('/availabilities/submit', {
      method: 'POST',
      body: JSON.stringify(dto)
    }),

  getMyAssignments: () => apiFetch('/shiftswaps/my-assignments'),

  getCoworkers: () => apiFetch('/shiftswaps/coworkers'),

  getPendingSwaps: () => apiFetch('/shiftswaps/pending'),

  createShiftSwap: (dto) =>
    apiFetch('/shiftswaps', {
      method: 'POST',
      body: JSON.stringify(dto)
    }),

  reviewShiftSwap: (dto) =>
    apiFetch('/shiftswaps/review', {
      method: 'POST',
      body: JSON.stringify(dto)
    }),

  getSupplyOrders: () => apiFetch('/supplyorders'),

  createSupplyOrder: (dto) =>
    apiFetch('/supplyorders', {
      method: 'POST',
      body: JSON.stringify(dto)
    }),

  updateSupplyOrderStatus: (orderId, status) =>
    apiFetch(`/supplyorders/${orderId}/status`, {
      method: 'PUT',
      body: JSON.stringify(status)
    }),

  getAdminStats: () => apiFetch('/admin/stats'),

  getAllUsers: () => apiFetch('/admin/users')
};
