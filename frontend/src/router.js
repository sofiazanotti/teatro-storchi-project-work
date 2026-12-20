import { ref } from 'vue'

const routeNames = new Set([
  'dashboard',
  'events',
  'performances',
  'reservations',
  'visitors',
  'feedback',
])

function readSectionFromHash() {
  const section = window.location.hash.replace(/^#\/?/, '').split('/')[0]
  return routeNames.has(section) ? section : 'dashboard'
}

export const currentSection = ref(readSectionFromHash())

if (!routeNames.has(window.location.hash.replace(/^#\/?/, '').split('/')[0])) {
  window.history.replaceState(null, '', `${window.location.pathname}${window.location.search}#/dashboard`)
}

function syncSectionFromLocation() {
  currentSection.value = readSectionFromHash()
}

window.addEventListener('popstate', syncSectionFromLocation)
window.addEventListener('hashchange', syncSectionFromLocation)

export function navigateToSection(section) {
  if (!routeNames.has(section) || currentSection.value === section) return

  window.history.pushState(null, '', `${window.location.pathname}${window.location.search}#/${section}`)
  currentSection.value = section
  window.scrollTo(0, 0)
}
