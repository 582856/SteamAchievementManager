import { createApp } from 'vue'
import { createVuetify } from 'vuetify'
import { VBtn, VCard, VProgressLinear, VProgressCircular } from 'vuetify/components'
import 'vuetify/styles'
import App from './App.vue'
import './style.css'

const vuetify = createVuetify({
  components: { VBtn, VCard, VProgressLinear, VProgressCircular },
  theme: {
    themes: { light: { colors: { primary: '#8c57ff', 'on-primary': '#ffffff', 'on-surface': '#433c50' } } },
  },
  defaults: { VBtn: { elevation: 0 }, VCard: { elevation: 0 } },
})
createApp(App).use(vuetify).mount('#app')
