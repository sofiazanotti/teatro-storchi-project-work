<script setup>
import { computed, onMounted, reactive, ref } from 'vue'
import { useDisplay, useTheme } from 'vuetify'
import { api } from './services/api'
import { currentSection as section, navigateToSection } from './router'

const theme = useTheme()
const { smAndDown: isMobile } = useDisplay()
const user = ref(null)
const authLoading = ref(true)
const loginBusy = ref(false)
const loginError = ref('')
const loginForm = reactive({ email: 'admin@teatrostorchi.demo', password: '' })
const isDarkTheme = computed(() => theme.global.current.value.dark)
const drawerPinned = ref(false)
const drawerExpanded = ref(false)
const drawerMobileOpen = ref(false)
const drawerLabelsVisible = computed(() => isMobile.value || drawerExpanded.value || drawerPinned.value)
let drawerCloseTimer
const loading = ref(false)
const saving = ref(false)
const dialog = ref('')
const snackbar = reactive({ show: false, text: '', color: 'success' })
const events = ref([])
const performances = ref([])
const visitors = ref([])
const reservations = ref([])
const feedback = ref([])
const eventSearch = ref('')
const reservationSearch = ref('')
const reservationStatusFilter = ref('')

const eventForm = reactive({ title: '', category: 'Prose', description: '', durationMinutes: 90 })
const performanceForm = reactive({ theaterEventId: null, startsAt: '', venueName: 'Teatro Storchi, Modena', capacity: 100, ticketPrice: 18 })
const visitorForm = reactive({ firstName: '', lastName: '', email: '', phone: '' })
const reservationForm = reactive({ theaterPerformanceId: null, theaterVisitorId: null, seats: 1 })
const feedbackForm = reactive({ reservationId: null, rating: 5, comment: '' })
const dialogOpen = computed({
  get: () => Boolean(dialog.value),
  set: (isOpen) => { if (!isOpen) dialog.value = '' },
})

const eventCategoryLabels = { Prose: 'Prosa', Comedy: 'Commedia', Music: 'Musica', Dance: 'Danza', Workshop: 'Laboratorio', Other: 'Altro' }
const performanceStatusLabels = { Scheduled: 'In programma', Completed: 'Svolta', Cancelled: 'Annullata' }
const reservationStatusLabels = { Confirmed: 'Confermata', Cancelled: 'Annullata' }
const eventCategoryOptions = Object.entries(eventCategoryLabels).map(([value, title]) => ({ value, title }))

const filteredEvents = computed(() => {
  const query = eventSearch.value.trim().toLocaleLowerCase('it')
  return events.value.filter((event) => !query || [event.title, event.description, eventCategoryLabels[event.category]]
    .some((value) => value?.toLocaleLowerCase('it').includes(query)))
})
const filteredReservations = computed(() => {
  const query = reservationSearch.value.trim().toLocaleLowerCase('it')
  return reservations.value.filter((item) => {
    const matchesText = !query || [item.confirmationCode, item.eventTitle, item.visitorName, item.visitorEmail]
      .some((value) => value?.toLocaleLowerCase('it').includes(query))
    return matchesText && (!reservationStatusFilter.value || item.status === reservationStatusFilter.value)
  })
})
const upcomingPerformances = computed(() => performances.value
  .filter((item) => item.status === 'Scheduled' && new Date(item.startsAtUtc) >= new Date())
  .sort((a, b) => new Date(a.startsAtUtc) - new Date(b.startsAtUtc)))
const confirmedReservations = computed(() => reservations.value.filter((item) => item.status === 'Confirmed'))
const averageRating = computed(() => feedback.value.length
  ? (feedback.value.reduce((sum, item) => sum + item.rating, 0) / feedback.value.length).toFixed(1)
  : '—')
const dashboardStats = computed(() => [
  { label: 'Spettacoli', value: events.value.length, detail: `${upcomingPerformances.value.length} repliche future` },
  { label: 'Prenotazioni attive', value: confirmedReservations.value.length, detail: 'posti confermati' },
  { label: 'Visitatori', value: visitors.value.length, detail: 'nell’anagrafica' },
  { label: 'Valutazione media', value: feedback.value.length ? `${averageRating.value} / 5` : '—', detail: `${feedback.value.length} feedback` },
])
const performanceOptions = computed(() => upcomingPerformances.value.map((item) => ({
  title: `${item.eventTitle} · ${formatDateTime(item.startsAtUtc)} · ${item.availableSeats} posti`,
  value: item.id,
})))
const feedbackReservationOptions = computed(() => reservations.value
  .filter((item) => item.status === 'Confirmed' && new Date(item.startsAtUtc) < new Date())
  .map((item) => ({ title: `${item.visitorName} · ${item.eventTitle} · ${formatDate(item.startsAtUtc)}`, value: item.id })))
const canSave = computed(() => {
  if (dialog.value === 'event') return Boolean(eventForm.title.trim() && eventForm.category && eventForm.durationMinutes > 0)
  if (dialog.value === 'performance') return Boolean(performanceForm.theaterEventId && performanceForm.startsAt && performanceForm.venueName.trim() && performanceForm.capacity > 0 && performanceForm.ticketPrice >= 0)
  if (dialog.value === 'visitor') return Boolean(visitorForm.firstName.trim() && visitorForm.lastName.trim() && visitorForm.email.trim())
  if (dialog.value === 'reservation') return Boolean(reservationForm.theaterPerformanceId && reservationForm.theaterVisitorId && reservationForm.seats > 0)
  if (dialog.value === 'feedback') return Boolean(feedbackForm.reservationId && feedbackForm.rating >= 1 && feedbackForm.rating <= 5)
  return false
})

const menuItems = [
  { value: 'dashboard', title: 'Panoramica', icon: 'mdi-view-dashboard-outline' },
  { value: 'events', title: 'Spettacoli', icon: 'mdi-drama-masks' },
  { value: 'performances', title: 'Repliche', icon: 'mdi-calendar-month-outline' },
  { value: 'reservations', title: 'Prenotazioni', icon: 'mdi-ticket-confirmation-outline' },
  { value: 'visitors', title: 'Pubblico', icon: 'mdi-account-group-outline' },
  { value: 'feedback', title: 'Feedback', icon: 'mdi-star-outline' },
]
const pageTitle = computed(() => menuItems.find((item) => item.value === section.value)?.title ?? 'Panoramica')

function notify(text, color = 'success') {
  snackbar.text = text
  snackbar.color = color
  snackbar.show = true
}

async function loadData() {
  loading.value = true
  try {
    const [eventData, performanceData, visitorData, reservationData, feedbackData] = await Promise.all([
      api.getTheaterEvents(),
      api.getTheaterPerformances(),
      api.getTheaterVisitors(),
      api.getTheaterReservations(),
      api.getTheaterFeedback(),
    ])
    events.value = eventData
    performances.value = performanceData
    visitors.value = visitorData
    reservations.value = reservationData
    feedback.value = feedbackData
  } catch (error) {
    notify(`Non riesco a caricare i dati del teatro: ${error.message}`, 'error')
  } finally {
    loading.value = false
  }
}

function toggleTheme() {
  const nextTheme = isDarkTheme.value ? 'teatroStorchi' : 'teatroStorchiDark'
  theme.global.name.value = nextTheme
  localStorage.setItem('teatro-storchi-theme', nextTheme)
}

async function login() {
  loginBusy.value = true
  loginError.value = ''
  try {
    user.value = await api.login({ email: loginForm.email.trim(), password: loginForm.password })
    loginForm.password = ''
    await loadData()
  } catch (error) {
    loginError.value = error.message || 'Accesso non riuscito.'
  } finally {
    loginBusy.value = false
  }
}

async function logout() {
  try {
    await api.logout()
  } catch {
    // Anche una sessione già scaduta deve riportare alla schermata di accesso.
  } finally {
    user.value = null
    events.value = []
    performances.value = []
    visitors.value = []
    reservations.value = []
    feedback.value = []
    loginForm.password = ''
    loginError.value = ''
  }
}

async function restoreSession() {
  authLoading.value = true
  try {
    user.value = await api.getCurrentUser()
    await loadData()
  } catch {
    user.value = null
  } finally {
    authLoading.value = false
  }
}

function selectSection(value) {
  navigateToSection(value)
  if (isMobile.value) drawerMobileOpen.value = false
}

function openDrawerOnHover() {
  if (isMobile.value) return
  clearTimeout(drawerCloseTimer)
  if (!drawerPinned.value) drawerExpanded.value = true
}

function scheduleDrawerClose() {
  if (isMobile.value) return
  clearTimeout(drawerCloseTimer)
  if (!drawerPinned.value) {
    drawerCloseTimer = setTimeout(() => { drawerExpanded.value = false }, 160)
  }
}

function toggleDrawerPinned() {
  if (isMobile.value) {
    drawerMobileOpen.value = !drawerMobileOpen.value
    return
  }
  drawerPinned.value = !drawerPinned.value
  drawerExpanded.value = drawerPinned.value
}

function updateDrawerVisibility(value) {
  if (isMobile.value) drawerMobileOpen.value = value
}

function openDialog(kind) {
  dialog.value = kind
  if (kind === 'event') Object.assign(eventForm, { title: '', category: 'Prose', description: '', durationMinutes: 90 })
  if (kind === 'performance') Object.assign(performanceForm, { theaterEventId: null, startsAt: localDateTimeInput(1, 20), venueName: 'Teatro Storchi, Modena', capacity: 100, ticketPrice: 18 })
  if (kind === 'visitor') Object.assign(visitorForm, { firstName: '', lastName: '', email: '', phone: '' })
  if (kind === 'reservation') Object.assign(reservationForm, { theaterPerformanceId: null, theaterVisitorId: null, seats: 1 })
  if (kind === 'feedback') Object.assign(feedbackForm, { reservationId: null, rating: 5, comment: '' })
}

async function saveEvent() {
  saving.value = true
  try {
    const created = await api.createTheaterEvent({
      title: eventForm.title.trim(),
      category: eventForm.category,
      description: eventForm.description || null,
      durationMinutes: Number(eventForm.durationMinutes),
    })
    events.value = [...events.value, created].sort((a, b) => a.title.localeCompare(b.title, 'it'))
    dialog.value = ''
    notify('Spettacolo aggiunto al catalogo.')
  } catch (error) {
    notify(`Salvataggio non riuscito: ${error.message}`, 'error')
  } finally {
    saving.value = false
  }
}

async function savePerformance() {
  saving.value = true
  try {
    await api.createTheaterPerformance({
      theaterEventId: Number(performanceForm.theaterEventId),
      startsAtUtc: new Date(performanceForm.startsAt).toISOString(),
      venueName: performanceForm.venueName.trim(),
      capacity: Number(performanceForm.capacity),
      ticketPrice: Number(performanceForm.ticketPrice),
    })
    dialog.value = ''
    await loadData()
    notify('Replica inserita in programmazione.')
  } catch (error) {
    notify(`Salvataggio non riuscito: ${error.message}`, 'error')
  } finally {
    saving.value = false
  }
}

async function saveVisitor() {
  saving.value = true
  try {
    const created = await api.createTheaterVisitor({ ...visitorForm })
    visitors.value = [...visitors.value, created].sort((a, b) => a.lastName.localeCompare(b.lastName, 'it'))
    dialog.value = ''
    notify('Visitatore registrato.')
  } catch (error) {
    notify(`Registrazione non riuscita: ${error.message}`, 'error')
  } finally {
    saving.value = false
  }
}

async function saveReservation() {
  saving.value = true
  try {
    await api.createTheaterReservation({
      theaterPerformanceId: Number(reservationForm.theaterPerformanceId),
      theaterVisitorId: Number(reservationForm.theaterVisitorId),
      seats: Number(reservationForm.seats),
    })
    dialog.value = ''
    await loadData()
    notify('Prenotazione confermata.')
  } catch (error) {
    notify(`Prenotazione non riuscita: ${error.message}`, 'error')
  } finally {
    saving.value = false
  }
}

async function cancelReservation(item) {
  try {
    await api.cancelTheaterReservation(item.id)
    await loadData()
    notify(`Prenotazione ${item.confirmationCode} annullata.`)
  } catch (error) {
    notify(`Annullamento non riuscito: ${error.message}`, 'error')
  }
}

async function updatePerformanceStatus(item, status) {
  try {
    await api.updateTheaterPerformanceStatus(item.id, status)
    await loadData()
    notify(status === 'Completed' ? 'Replica segnata come svolta.' : 'Replica annullata; le prenotazioni collegate sono state annullate.')
  } catch (error) {
    notify(`Aggiornamento replica non riuscito: ${error.message}`, 'error')
  }
}

async function saveFeedback() {
  saving.value = true
  try {
    const reservation = reservations.value.find((item) => item.id === Number(feedbackForm.reservationId))
    if (!reservation) throw new Error('Seleziona una prenotazione valida.')
    await api.createTheaterFeedback({
      theaterPerformanceId: reservation.theaterPerformanceId,
      theaterVisitorId: reservation.theaterVisitorId,
      rating: Number(feedbackForm.rating),
      comment: feedbackForm.comment || null,
    })
    dialog.value = ''
    await loadData()
    notify('Feedback registrato. Grazie per il contributo.')
  } catch (error) {
    notify(`Salvataggio feedback non riuscito: ${error.message}`, 'error')
  } finally {
    saving.value = false
  }
}

function saveDialog() {
  if (dialog.value === 'event') return saveEvent()
  if (dialog.value === 'performance') return savePerformance()
  if (dialog.value === 'visitor') return saveVisitor()
  if (dialog.value === 'reservation') return saveReservation()
  if (dialog.value === 'feedback') return saveFeedback()
}

function localDateTimeInput(daysFromToday, hour) {
  const date = new Date()
  date.setDate(date.getDate() + daysFromToday)
  date.setHours(hour, 0, 0, 0)
  return new Date(date.getTime() - date.getTimezoneOffset() * 60000).toISOString().slice(0, 16)
}

function formatDate(value) {
  return value ? new Date(value).toLocaleDateString('it-IT', { day: '2-digit', month: 'short', year: 'numeric' }) : '—'
}

function formatDateTime(value) {
  return value ? new Date(value).toLocaleString('it-IT', { weekday: 'short', day: '2-digit', month: 'short', hour: '2-digit', minute: '2-digit' }) : '—'
}

function formatPrice(value) {
  return new Intl.NumberFormat('it-IT', { style: 'currency', currency: 'EUR' }).format(value ?? 0)
}

function reservationOpen(item) {
  return item.status === 'Confirmed' && new Date(item.startsAtUtc) > new Date()
}

onMounted(restoreSession)
</script>

<template>
  <v-app>
    <v-main v-if="authLoading" class="login-screen">
      <v-progress-circular indeterminate color="primary" size="42" />
    </v-main>

    <v-main v-else-if="!user" class="login-screen">
      <v-btn class="position-absolute ma-4" style="right: 0; top: 0" :icon="isDarkTheme ? 'mdi-weather-sunny' : 'mdi-weather-night'" variant="tonal" :aria-label="isDarkTheme ? 'Attiva tema chiaro' : 'Attiva tema scuro'" @click="toggleTheme" />
      <v-card class="login-card" variant="outlined">
        <v-card-text class="pa-8 pa-sm-10">
          <div class="page-kicker">TEATRO STORCHI · MODENA</div>
          <h1 class="editorial-title text-h3 font-weight-regular mt-1">Accedi</h1>
          <p class="text-body-2 text-medium-emphasis mt-2 mb-7">Area riservata al personale del teatro.</p>
          <v-form @submit.prevent="login">
            <v-text-field v-model="loginForm.email" label="Email" type="email" autocomplete="username" variant="outlined" required />
            <v-text-field v-model="loginForm.password" label="Password" type="password" autocomplete="current-password" variant="outlined" required />
            <v-alert v-if="loginError" class="mb-4" type="error" variant="tonal" density="compact">{{ loginError }}</v-alert>
            <v-btn block color="primary" size="large" type="submit" :loading="loginBusy" :disabled="!loginForm.email.trim() || !loginForm.password">Accedi</v-btn>
          </v-form>
          <v-divider class="my-6" />
          <div class="text-caption text-medium-emphasis">Account demo</div>
          <div class="text-body-2 mt-1"><strong>admin@teatrostorchi.demo</strong></div>
          <div class="text-body-2">Password: <strong>StorchiDemo2026!</strong></div>
        </v-card-text>
      </v-card>
    </v-main>

    <template v-else>
    <v-navigation-drawer
      class="app-drawer"
      :permanent="!isMobile"
      :temporary="isMobile"
      :model-value="isMobile ? drawerMobileOpen : true"
      :rail="!isMobile && !drawerPinned"
      :expanded="isMobile || drawerExpanded"
      :width="isMobile ? 280 : 244"
      rail-width="68"
      :scrim="isMobile"
      color="surface"
      @update:model-value="updateDrawerVisibility"
      @mouseenter="openDrawerOnHover"
      @mouseleave="scheduleDrawerClose"
    >
      <div v-if="drawerLabelsVisible" class="brand-block d-flex align-center ga-3">
        <div><div class="brand-name">Teatro Storchi</div><div class="brand-caption">Gestionale culturale</div></div>
        <v-spacer v-if="!isMobile" />
        <v-tooltip v-if="!isMobile">
          <template #activator="{ props }">
            <v-btn v-bind="props" class="drawer-pin-button" :icon="drawerPinned ? 'mdi-pin' : 'mdi-pin-outline'" size="small" variant="text" :aria-label="drawerPinned ? 'Sblocca menu' : 'Fissa menu aperto'" @click.stop="toggleDrawerPinned" />
          </template>
          <span>{{ drawerPinned ? 'Sblocca il menu' : 'Fissa il menu aperto' }}</span>
        </v-tooltip>
      </div>
      <v-divider v-if="drawerLabelsVisible" />
      <div v-if="drawerLabelsVisible" class="nav-section-label">GESTIONE</div>
      <v-list nav density="comfortable">
        <v-list-item v-for="item in menuItems" :key="item.value" :active="section === item.value" color="primary" :prepend-icon="item.icon" :title="item.title" :aria-label="item.title" @click="selectSection(item.value)">
          <v-tooltip v-if="!drawerLabelsVisible" activator="parent" location="end">{{ item.title }}</v-tooltip>
        </v-list-item>
      </v-list>
      <template #append>
        <v-divider />
        <div class="pa-4 d-flex align-center ga-3" :class="{ 'justify-center px-0': !drawerLabelsVisible }">
          <v-tooltip v-if="!drawerLabelsVisible" activator="parent" location="end">{{ user.displayName }} · {{ user.role === 'Administrator' ? 'Amministratore' : 'Staff' }}</v-tooltip>
          <v-avatar color="primary" variant="outlined" size="34"><span class="text-caption">{{ user.displayName.slice(0, 1).toUpperCase() }}</span></v-avatar>
          <div v-if="drawerLabelsVisible"><div class="text-body-2 font-weight-medium">{{ user.displayName }}</div><div class="text-caption text-medium-emphasis">{{ user.role === 'Administrator' ? 'Amministratore' : 'Staff' }}</div></div>
        </div>
      </template>
    </v-navigation-drawer>

    <v-app-bar class="app-toolbar" flat color="background">
      <v-tooltip v-if="isMobile" location="bottom">
        <template #activator="{ props }">
          <v-btn v-bind="props" class="ml-2 toolbar-menu-button" :icon="drawerMobileOpen ? 'mdi-close' : 'mdi-menu'" variant="text" :aria-label="drawerMobileOpen ? 'Chiudi menu' : 'Apri menu'" @click="toggleDrawerPinned" />
        </template>
        <span>{{ drawerMobileOpen ? 'Chiudi menu' : 'Apri menu' }}</span>
      </v-tooltip>
      <v-app-bar-title class="toolbar-context"><span class="toolbar-context-prefix">AREA STAFF <span>/</span> </span>{{ pageTitle }}</v-app-bar-title>
      <v-btn class="toolbar-theme-button" :icon="isDarkTheme ? 'mdi-weather-sunny' : 'mdi-weather-night'" variant="text" :aria-label="isDarkTheme ? 'Attiva tema chiaro' : 'Attiva tema scuro'" @click="toggleTheme" />
      <v-btn class="toolbar-logout-button mr-2 mr-sm-3" :icon="isMobile ? 'mdi-logout' : undefined" :prepend-icon="isMobile ? undefined : 'mdi-logout'" variant="text" aria-label="Esci" @click="logout"><span v-if="!isMobile">Esci</span></v-btn>
    </v-app-bar>

    <v-main>
      <v-container fluid class="page-shell pa-6 pa-lg-9">
        <div class="page-heading d-flex align-end justify-space-between ga-6">
          <div>
            <div class="page-kicker">TEATRO STORCHI · MODENA</div>
            <h1 class="page-title">{{ pageTitle }}</h1>
            <div class="page-description">{{ section === 'dashboard' ? 'Programmazione e attività del pubblico.' : section === 'events' ? 'Catalogo degli spettacoli e delle iniziative culturali.' : section === 'performances' ? 'Calendario e disponibilità dei posti.' : section === 'reservations' ? 'Prenotazioni del pubblico.' : section === 'visitors' ? 'Anagrafica dei visitatori registrati.' : 'Valutazioni e commenti dopo gli spettacoli.' }}</div>
          </div>
          <div class="d-flex ga-2">
            <v-btn icon="mdi-refresh" variant="text" aria-label="Aggiorna dati" :loading="loading" @click="loadData" />
            <v-btn v-if="section === 'events'" color="primary" prepend-icon="mdi-plus" @click="openDialog('event')">Nuovo spettacolo</v-btn>
            <v-btn v-if="section === 'performances'" color="primary" prepend-icon="mdi-calendar-plus" :disabled="events.length === 0" @click="openDialog('performance')">Nuova replica</v-btn>
            <v-btn v-if="section === 'reservations'" color="primary" prepend-icon="mdi-ticket-plus-outline" :disabled="performanceOptions.length === 0 || visitors.length === 0" @click="openDialog('reservation')">Nuova prenotazione</v-btn>
            <v-btn v-if="section === 'visitors'" color="primary" prepend-icon="mdi-account-plus-outline" @click="openDialog('visitor')">Registra visitatore</v-btn>
            <v-btn v-if="section === 'feedback'" color="primary" prepend-icon="mdi-star-plus-outline" :disabled="feedbackReservationOptions.length === 0" @click="openDialog('feedback')">Nuovo feedback</v-btn>
          </div>
        </div>

        <template v-if="section === 'dashboard'">
          <v-card class="metric-strip" variant="outlined">
            <v-row no-gutters>
              <v-col v-for="stat in dashboardStats" :key="stat.label" cols="6" md="3" class="metric-cell">
                <div class="metric-label">{{ stat.label }}</div>
                <div class="metric-value">{{ stat.value }}</div>
                <div class="text-caption text-medium-emphasis mt-2">{{ stat.detail }}</div>
              </v-col>
            </v-row>
          </v-card>

          <v-row>
            <v-col cols="12" lg="7">
              <v-card variant="outlined">
                <v-toolbar class="section-toolbar" color="surface"><v-toolbar-title>Prossime repliche</v-toolbar-title><v-spacer /><v-btn variant="text" append-icon="mdi-arrow-right" @click="selectSection('performances')">Calendario</v-btn></v-toolbar>
                <v-divider />
                <v-list v-if="upcomingPerformances.length" lines="two">
                  <v-list-item v-for="item in upcomingPerformances.slice(0, 5)" :key="item.id" prepend-icon="mdi-calendar-star" :title="item.eventTitle" :subtitle="`${formatDateTime(item.startsAtUtc)} · ${item.venueName} · ${item.availableSeats} posti disponibili`">
                    <template #append><v-chip v-if="item.isDemoData" size="x-small" color="secondary" variant="tonal">Demo</v-chip><span class="ml-3 text-body-2 font-weight-medium">{{ formatPrice(item.ticketPrice) }}</span></template>
                  </v-list-item>
                </v-list>
                <v-card-text v-else class="text-center text-medium-emphasis py-8">Nessuna replica programmata.</v-card-text>
              </v-card>
            </v-col>
            <v-col cols="12" lg="5">
              <v-card variant="outlined" class="h-100">
                <v-toolbar class="section-toolbar" color="surface"><v-toolbar-title>Attivita rapide</v-toolbar-title></v-toolbar><v-divider />
                <v-list>
                  <v-list-item prepend-icon="mdi-calendar-plus" title="Programma una replica" subtitle="Definisci data, capienza e prezzo" @click="selectSection('performances')" />
                  <v-list-item prepend-icon="mdi-ticket-plus-outline" title="Registra una prenotazione" subtitle="Assegna posti a un visitatore" @click="selectSection('reservations')" />
                  <v-list-item prepend-icon="mdi-star-plus-outline" title="Consulta il feedback" subtitle="Raccogli opinioni dopo gli eventi" @click="selectSection('feedback')" />
                </v-list>
                <v-card-text class="text-caption text-medium-emphasis">Le voci contrassegnate Demo sono dati dimostrativi, non la programmazione ufficiale del teatro.</v-card-text>
              </v-card>
            </v-col>
          </v-row>
        </template>

        <template v-else-if="section === 'events'">
          <v-card variant="outlined">
            <v-toolbar class="section-toolbar" color="surface"><v-toolbar-title>Catalogo spettacoli</v-toolbar-title><v-spacer /><v-text-field v-model="eventSearch" class="mr-4" density="compact" hide-details label="Cerca spettacolo" prepend-inner-icon="mdi-magnify" variant="outlined" style="max-width: 300px" /></v-toolbar>
            <v-divider />
            <v-row v-if="filteredEvents.length" class="pa-3">
              <v-col v-for="event in filteredEvents" :key="event.id" cols="12" md="6" xl="4">
                <v-card variant="outlined" class="event-card">
                  <v-card-text>
                    <div class="d-flex align-center justify-space-between mb-4"><span class="text-overline text-medium-emphasis">{{ eventCategoryLabels[event.category] }}</span><v-chip v-if="event.isDemoData" size="x-small" color="secondary" variant="outlined">Demo</v-chip></div>
                    <div class="event-title">{{ event.title }}</div>
                    <div class="text-body-2 text-medium-emphasis mt-2">{{ event.description || 'Nessuna descrizione inserita.' }}</div>
                    <v-divider class="my-4" />
                    <div class="d-flex justify-space-between text-body-2"><span>Durata</span><strong>{{ event.durationMinutes }} min</strong></div>
                    <div class="d-flex justify-space-between text-body-2 mt-2"><span>Repliche in calendario</span><strong>{{ event.performanceCount }}</strong></div>
                  </v-card-text>
                  <v-card-actions><v-btn variant="text" color="primary" append-icon="mdi-arrow-right" @click="selectSection('performances')">Apri programmazione</v-btn></v-card-actions>
                </v-card>
              </v-col>
            </v-row>
            <v-card-text v-else class="text-center py-12"><div class="text-h6">Nessuno spettacolo trovato</div><div class="text-body-2 text-medium-emphasis mt-2">Aggiungi uno spettacolo al catalogo del teatro.</div><v-btn class="mt-4" color="primary" prepend-icon="mdi-plus" @click="openDialog('event')">Nuovo spettacolo</v-btn></v-card-text>
          </v-card>
        </template>

        <template v-else-if="section === 'performances'">
          <v-card variant="outlined">
            <v-toolbar class="section-toolbar" color="surface"><v-toolbar-title>Calendario repliche</v-toolbar-title><v-spacer /><v-chip class="mr-4" color="secondary" variant="tonal">{{ upcomingPerformances.length }} in programma</v-chip></v-toolbar><v-divider />
            <v-table class="admin-table" hover>
              <thead><tr><th>DATA E ORA</th><th>SPETTACOLO</th><th>SEDE</th><th>POSTI DISPONIBILI</th><th>PREZZO</th><th>STATO</th><th class="text-right">AZIONI</th></tr></thead>
              <tbody>
                <tr v-if="loading"><td colspan="7" class="text-center pa-8"><v-progress-circular indeterminate color="primary" /><span class="ml-3">Caricamento programmazione.</span></td></tr>
                <tr v-else-if="performances.length === 0"><td colspan="7" class="text-center pa-8 text-medium-emphasis">Il calendario non contiene ancora repliche.</td></tr>
                <tr v-for="item in performances" v-else :key="item.id">
                  <td class="font-weight-medium">{{ formatDateTime(item.startsAtUtc) }}</td>
                  <td><div class="font-weight-medium">{{ item.eventTitle }}</div><div class="text-caption text-medium-emphasis">{{ eventCategoryLabels[item.category] }} <v-chip v-if="item.isDemoData" class="ml-1" size="x-small" color="secondary" variant="tonal">Demo</v-chip></div></td>
                  <td>{{ item.venueName }}</td>
                  <td><div class="font-weight-medium">{{ item.availableSeats }} / {{ item.capacity }}</div><v-progress-linear class="mt-2" :model-value="item.capacity ? item.reservedSeats / item.capacity * 100 : 0" color="secondary" rounded height="5" style="max-width: 150px" /></td>
                  <td>{{ formatPrice(item.ticketPrice) }}</td>
                  <td><v-chip size="small" :color="item.status === 'Completed' ? 'success' : item.status === 'Cancelled' ? 'error' : 'primary'" variant="tonal">{{ performanceStatusLabels[item.status] }}</v-chip></td>
                  <td class="text-right text-no-wrap"><v-btn v-if="item.status === 'Scheduled' && new Date(item.startsAtUtc) <= new Date()" icon="mdi-check" size="small" color="success" variant="tonal" aria-label="Segna replica svolta" @click="updatePerformanceStatus(item, 'Completed')" /><v-btn v-if="item.status === 'Scheduled' && new Date(item.startsAtUtc) > new Date()" icon="mdi-cancel" size="small" color="error" variant="text" aria-label="Annulla replica" @click="updatePerformanceStatus(item, 'Cancelled')" /></td>
                </tr>
              </tbody>
            </v-table>
          </v-card>
        </template>

        <template v-else-if="section === 'reservations'">
          <v-card variant="outlined">
            <v-toolbar class="section-toolbar" color="surface"><v-toolbar-title>Prenotazioni</v-toolbar-title><v-spacer /><v-select v-model="reservationStatusFilter" class="mr-3 mt-5" :items="[{ title: 'Tutti gli stati', value: '' }, { title: 'Confermate', value: 'Confirmed' }, { title: 'Annullate', value: 'Cancelled' }]" item-title="title" item-value="value" density="compact" hide-details variant="outlined" style="max-width: 170px" /><v-text-field v-model="reservationSearch" class="mr-4 mt-5" density="compact" hide-details label="Cerca prenotazione" prepend-inner-icon="mdi-magnify" variant="outlined" style="max-width: 260px" /></v-toolbar><v-divider />
            <v-table class="admin-table" hover>
              <thead><tr><th>CODICE</th><th>VISITATORE</th><th>SPETTACOLO</th><th>REPLICA</th><th>POSTI</th><th>TOTALE</th><th>STATO</th><th></th></tr></thead>
              <tbody>
                <tr v-if="loading"><td colspan="8" class="text-center pa-8"><v-progress-circular indeterminate color="primary" /><span class="ml-3">Caricamento prenotazioni.</span></td></tr>
                <tr v-else-if="filteredReservations.length === 0"><td colspan="8" class="text-center pa-8 text-medium-emphasis">Nessuna prenotazione corrisponde ai filtri.</td></tr>
                <tr v-for="item in filteredReservations" v-else :key="item.id">
                  <td><v-chip size="small" variant="tonal">{{ item.confirmationCode }}</v-chip><v-chip v-if="item.isDemoData" class="ml-1" size="x-small" color="secondary" variant="tonal">Demo</v-chip></td>
                  <td><div class="font-weight-medium">{{ item.visitorName }}</div><div class="text-caption text-medium-emphasis">{{ item.visitorEmail }}</div></td>
                  <td>{{ item.eventTitle }}</td>
                  <td>{{ formatDateTime(item.startsAtUtc) }}</td>
                  <td>{{ item.seats }}</td>
                  <td class="font-weight-medium">{{ formatPrice(item.totalPrice) }}</td>
                  <td><v-chip size="small" :color="item.status === 'Confirmed' ? 'success' : 'default'" variant="tonal">{{ reservationStatusLabels[item.status] }}</v-chip></td>
                  <td class="text-right"><v-btn v-if="reservationOpen(item)" icon="mdi-cancel" size="small" color="error" variant="text" aria-label="Annulla prenotazione" @click="cancelReservation(item)" /></td>
                </tr>
              </tbody>
            </v-table>
          </v-card>
        </template>

        <template v-else-if="section === 'visitors'">
          <v-card variant="outlined">
            <v-toolbar class="section-toolbar" color="surface"><v-toolbar-title>Anagrafica visitatori</v-toolbar-title><v-spacer /><v-chip class="mr-4" color="primary" variant="tonal">{{ visitors.length }} registrati</v-chip></v-toolbar><v-divider />
            <v-table class="admin-table" hover>
              <thead><tr><th>NOME</th><th>EMAIL</th><th>TELEFONO</th><th>PRENOTAZIONI</th><th>REGISTRATO IL</th></tr></thead>
              <tbody>
                <tr v-if="loading"><td colspan="5" class="text-center pa-8"><v-progress-circular indeterminate color="primary" /><span class="ml-3">Caricamento visitatori.</span></td></tr>
                <tr v-else-if="visitors.length === 0"><td colspan="5" class="text-center pa-8 text-medium-emphasis">Nessun visitatore registrato.</td></tr>
                <tr v-for="item in visitors" v-else :key="item.id"><td class="font-weight-medium">{{ item.firstName }} {{ item.lastName }} <v-chip v-if="item.isDemoData" class="ml-1" size="x-small" color="secondary" variant="tonal">Demo</v-chip></td><td>{{ item.email }}</td><td>{{ item.phone || '—' }}</td><td>{{ item.reservationCount }}</td><td>{{ formatDate(item.createdAtUtc) }}</td></tr>
              </tbody>
            </v-table>
          </v-card>
        </template>

        <template v-else>
          <v-card class="metric-strip" variant="outlined">
            <v-row no-gutters>
              <v-col cols="6" class="metric-cell"><div class="metric-label">Feedback ricevuti</div><div class="metric-value">{{ feedback.length }}</div></v-col>
              <v-col cols="6" class="metric-cell"><div class="metric-label">Valutazione media</div><div class="metric-value">{{ feedback.length ? `${averageRating} / 5` : '—' }}</div></v-col>
            </v-row>
          </v-card>
          <v-card variant="outlined">
            <v-toolbar class="section-toolbar" color="surface"><v-toolbar-title>Opinioni del pubblico</v-toolbar-title><v-spacer /><v-btn v-if="feedbackReservationOptions.length" color="primary" variant="tonal" prepend-icon="mdi-star-plus-outline" @click="openDialog('feedback')">Registra feedback</v-btn></v-toolbar><v-divider />
            <v-list v-if="feedback.length" lines="three">
              <v-list-item v-for="item in feedback" :key="item.id" prepend-icon="mdi-account-voice">
                <v-list-item-title class="font-weight-medium">{{ item.eventTitle }} <span class="text-medium-emphasis font-weight-regular">· {{ item.visitorName }}</span> <v-chip v-if="item.isDemoData" size="x-small" color="secondary" variant="tonal">Demo</v-chip></v-list-item-title>
                <v-list-item-subtitle class="mt-1">{{ item.comment || 'Nessun commento testuale.' }}</v-list-item-subtitle>
                <template #append><div class="text-no-wrap"><v-icon v-for="star in 5" :key="star" :icon="star <= item.rating ? 'mdi-star' : 'mdi-star-outline'" color="secondary" size="small" /><div class="text-caption text-medium-emphasis text-right">{{ formatDate(item.createdAtUtc) }}</div></div></template>
              </v-list-item>
            </v-list>
            <v-card-text v-else class="text-center py-12 text-medium-emphasis">Non ci sono ancora feedback. Le recensioni si possono registrare dopo una replica svolta, per visitatori con prenotazione.</v-card-text>
          </v-card>
        </template>
      </v-container>
    </v-main>

    <v-dialog v-model="dialogOpen" max-width="620">
      <v-card>
        <v-card-title class="text-h6">{{ dialog === 'event' ? 'Nuovo spettacolo' : dialog === 'performance' ? 'Programma una replica' : dialog === 'visitor' ? 'Registra visitatore' : dialog === 'reservation' ? 'Nuova prenotazione' : 'Registra feedback' }}</v-card-title>
        <v-card-subtitle>Teatro Storchi · Gestione del catalogo e del pubblico</v-card-subtitle>
        <v-divider class="mt-4" />
        <v-card-text class="pt-5">
          <template v-if="dialog === 'event'">
            <v-text-field v-model="eventForm.title" autofocus label="Titolo spettacolo *" variant="outlined" />
            <v-row><v-col cols="12" sm="7"><v-select v-model="eventForm.category" :items="eventCategoryOptions" item-title="title" item-value="value" label="Categoria *" variant="outlined" /></v-col><v-col cols="12" sm="5"><v-text-field v-model.number="eventForm.durationMinutes" label="Durata (minuti) *" type="number" min="1" max="600" variant="outlined" /></v-col></v-row>
            <v-textarea v-model="eventForm.description" label="Descrizione" rows="3" auto-grow variant="outlined" />
          </template>
          <template v-else-if="dialog === 'performance'">
            <v-select v-model="performanceForm.theaterEventId" :items="events.filter((item) => item.isPublished).map((item) => ({ title: item.title, value: item.id }))" item-title="title" item-value="value" label="Spettacolo *" variant="outlined" />
            <v-text-field v-model="performanceForm.startsAt" label="Data e ora *" type="datetime-local" variant="outlined" />
            <v-text-field v-model="performanceForm.venueName" label="Sede / sala *" variant="outlined" />
            <v-row><v-col cols="12" sm="6"><v-text-field v-model.number="performanceForm.capacity" label="Capienza *" type="number" min="1" max="5000" variant="outlined" /></v-col><v-col cols="12" sm="6"><v-text-field v-model.number="performanceForm.ticketPrice" label="Prezzo biglietto" type="number" min="0" step="0.5" prefix="€" variant="outlined" /></v-col></v-row>
          </template>
          <template v-else-if="dialog === 'visitor'">
            <v-row><v-col cols="12" sm="6"><v-text-field v-model="visitorForm.firstName" autofocus label="Nome *" variant="outlined" /></v-col><v-col cols="12" sm="6"><v-text-field v-model="visitorForm.lastName" label="Cognome *" variant="outlined" /></v-col></v-row>
            <v-text-field v-model="visitorForm.email" label="Email *" type="email" variant="outlined" />
            <v-text-field v-model="visitorForm.phone" label="Telefono" variant="outlined" />
          </template>
          <template v-else-if="dialog === 'reservation'">
            <v-select v-model="reservationForm.theaterPerformanceId" :items="performanceOptions" item-title="title" item-value="value" label="Replica *" variant="outlined" />
            <v-select v-model="reservationForm.theaterVisitorId" :items="visitors.map((item) => ({ title: `${item.firstName} ${item.lastName} · ${item.email}`, value: item.id }))" item-title="title" item-value="value" label="Visitatore *" variant="outlined" />
            <v-text-field v-model.number="reservationForm.seats" label="Numero posti *" type="number" min="1" max="20" variant="outlined" />
            <v-alert type="info" variant="tonal" density="compact">La disponibilita viene ricontrollata dal backend prima della conferma.</v-alert>
          </template>
          <template v-else-if="dialog === 'feedback'">
            <v-select v-model="feedbackForm.reservationId" :items="feedbackReservationOptions" item-title="title" item-value="value" label="Prenotazione del visitatore *" variant="outlined" />
            <div class="text-body-2 mb-2">Valutazione</div><v-rating v-model="feedbackForm.rating" color="secondary" active-color="secondary" hover />
            <v-textarea v-model="feedbackForm.comment" label="Commento" rows="3" auto-grow variant="outlined" />
          </template>
        </v-card-text>
        <v-divider />
        <v-card-actions><v-spacer /><v-btn variant="text" @click="dialog = ''">Annulla</v-btn><v-btn color="primary" :disabled="!canSave" :loading="saving" @click="saveDialog">Salva</v-btn></v-card-actions>
      </v-card>
    </v-dialog>
    <v-snackbar v-model="snackbar.show" :color="snackbar.color" location="bottom right" timeout="4500">{{ snackbar.text }}</v-snackbar>
    </template>
  </v-app>
</template>
