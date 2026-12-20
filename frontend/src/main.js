import { createApp } from 'vue'
import '@mdi/font/css/materialdesignicons.css'
import 'vuetify/styles'
import { createVuetify } from 'vuetify'
import * as components from 'vuetify/components'
import * as directives from 'vuetify/directives'
import App from './App.vue'
import './style.css'

const vuetify = createVuetify({
  components,
  directives,
  defaults: {
    VCard: { rounded: 'lg', elevation: 0 },
    VBtn: { rounded: 'md', elevation: 0 },
    VTextField: { density: 'comfortable' },
    VSelect: { density: 'comfortable' },
  },
  theme: {
    defaultTheme: localStorage.getItem('teatro-storchi-theme') === 'teatroStorchiDark'
      ? 'teatroStorchiDark'
      : 'teatroStorchi',
    themes: {
      teatroStorchi: {
        dark: false,
        colors: {
          primary: '#8e2430',
          secondary: '#514447',
          background: '#f3f0f0',
          surface: '#fbf9f9',
          success: '#526b5a',
          error: '#a32e3b',
        },
      },
      teatroStorchiDark: {
        dark: true,
        colors: {
          primary: '#cf4a56',
          secondary: '#b8a4a5',
          background: '#121011',
          surface: '#1d1a1b',
          success: '#86a18b',
          error: '#e06a73',
          info: '#9aafb8',
          warning: '#c68a55',
        },
      },
    },
  },
})

createApp(App).use(vuetify).mount('#app')

