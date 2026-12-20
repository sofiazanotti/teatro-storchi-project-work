async function request(path, options = {}) {
  const response = await fetch(path, {
    ...options,
    credentials: 'include',
    headers: {
      ...(options.body ? { 'Content-Type': 'application/json' } : {}),
      ...options.headers,
    },
  })

  if (!response.ok) {
    let message = `Errore HTTP ${response.status}`
    try {
      const body = await response.json()
      message = body.message || body.title || message
    } catch {
      // La risposta potrebbe non contenere JSON.
    }
    throw new Error(message)
  }

  if (response.status === 204) return null
  return response.json()
}

export const api = {
  login: (data) => request('/api/auth/login', {
    method: 'POST',
    body: JSON.stringify(data),
  }),
  getCurrentUser: () => request('/api/auth/me'),
  logout: () => request('/api/auth/logout', { method: 'POST' }),
  getTheaterEvents: () => request('/api/theater/events'),
  createTheaterEvent: (data) => request('/api/theater/events', {
    method: 'POST',
    body: JSON.stringify(data),
  }),
  getTheaterPerformances: () => request('/api/theater/performances'),
  createTheaterPerformance: (data) => request('/api/theater/performances', {
    method: 'POST',
    body: JSON.stringify(data),
  }),
  updateTheaterPerformanceStatus: (id, status) => request(`/api/theater/performances/${id}/status`, {
    method: 'PATCH',
    body: JSON.stringify({ status }),
  }),
  getTheaterVisitors: () => request('/api/theater/visitors'),
  createTheaterVisitor: (data) => request('/api/theater/visitors', {
    method: 'POST',
    body: JSON.stringify(data),
  }),
  getTheaterReservations: () => request('/api/theater/reservations'),
  createTheaterReservation: (data) => request('/api/theater/reservations', {
    method: 'POST',
    body: JSON.stringify(data),
  }),
  cancelTheaterReservation: (id) => request(`/api/theater/reservations/${id}/cancel`, {
    method: 'PATCH',
  }),
  getTheaterFeedback: () => request('/api/theater/feedback'),
  createTheaterFeedback: (data) => request('/api/theater/feedback', {
    method: 'POST',
    body: JSON.stringify(data),
  }),
}
