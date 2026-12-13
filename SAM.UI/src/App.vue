<script setup>
import { nextTick, onMounted, ref } from 'vue'
import { RefreshCw, Plus, ChevronLeft, X, CircleAlert } from 'lucide-vue-next'
import Sidenav from './material/Sidenav.vue'
import Library from './Library.vue'
import Manager from './Manager.vue'

const bridge = window.chrome?.webview
const preview = import.meta.env.DEV && !bridge
const page = ref(''),
  busy = ref(true),
  scanning = ref(false),
  progress = ref(0),
  libraryError = ref(''),
  error = ref(''),
  toast = ref('')
const games = ref([]),
  game = ref({}),
  manager = ref(),
  library = ref()
let timeout,
  demo,
  libraryScroll = 0
function showLibrary() {
  page.value = 'library'
  game.value = {}
  busy.value = false
  error.value = libraryError.value
  toast.value = ''
  nextTick(() => window.scrollTo(0, libraryScroll))
}
function notify(text) {
  toast.value = text
  clearTimeout(timeout)
  timeout = setTimeout(() => (toast.value = ''), 3200)
}
function send(action, data = '') {
  if (bridge) bridge.postMessage({ action, data: String(data) })
  else if (demo) demo(action, data)
}
function receive(msg) {
  switch (msg.type) {
    case 'loading':
      if (msg.page === 'library') {
        scanning.value = true
        progress.value = 0
        libraryError.value = ''
        games.value = []
        libraryScroll = 0
      } else {
        if (page.value === 'library') libraryScroll = window.scrollY
        window.scrollTo(0, 0)
        game.value = { id: msg.id, name: msg.name }
        send('dirty', false)
      }
      busy.value = true
      error.value = ''
      page.value = msg.page
      break
    case 'batch':
      progress.value = msg.progress
      games.value.push(...msg.games)
      if (page.value === 'library' && games.value.length) busy.value = false
      break
    case 'libraryDone':
      scanning.value = false
      libraryError.value = msg.message || ''
      if (page.value === 'library') {
        busy.value = false
        error.value = libraryError.value
      }
      break
    case 'back':
      showLibrary()
      if (msg.message) notify(msg.message)
      break
    case 'library':
      scanning.value = false
      games.value = msg.games
      libraryError.value = msg.message || ''
      showLibrary()
      break
    case 'added':
    case 'updated': {
      const index = games.value.findIndex((g) => g.id === msg.game.id)
      if (index === -1) games.value.push(msg.game)
      else games.value[index] = msg.game
      if (msg.type === 'added') {
        error.value = ''
        library.value?.added(msg.game)
      }
      break
    }
    case 'opened':
      library.value?.remember(msg.id)
      break
    case 'game':
      busy.value = false
      error.value = ''
      game.value = { ...game.value, ...msg }
      break
    case 'saved':
      notify(msg.message)
      break
    case 'error':
      busy.value = false
      manager.value?.failed()
      if (page.value === 'library' && library.value?.showError(msg.message)) break
      if (page.value === 'game' ? game.value.achievements : games.value.length) notify(msg.message)
      else error.value = msg.message
      break
  }
}
onMounted(async () => {
  if (preview) demo = (await import('./preview.js')).createPreview(receive)
  if (!bridge && !demo) {
    busy.value = false
    error.value = '请启动 SAM.Picker.exe 打开游戏库。'
    return
  }
  bridge?.addEventListener('message', (e) => receive(e.data))
  send('ready')
})
</script>

<template>
  <Sidenav :preview="preview" :connected="!!bridge" />
  <main>
    <header class="mast bar">
      <div class="grow heading">
        <h1 :title="page === 'game' ? game.name : ''">
          {{ page === 'game' ? game.name || '成就管理' : '游戏库' }}
        </h1>
        <span v-if="page === 'game'">App ID {{ game.id }}</span>
      </div>
      <span class="scan" v-if="page === 'library' && scanning && !busy">核对中 {{ progress }}%</span>
      <div id="library-search" v-show="page === 'library'"></div>
      <button
        v-if="page"
        class="icon"
        :disabled="busy || (page === 'library' && scanning) || manager?.saving"
        aria-label="刷新"
        title="刷新"
        @click="manager ? manager.refresh() : send('refresh')"
      >
        <RefreshCw :class="{ spin: busy }" />
      </button>
      <VBtn v-if="page === 'library'" color="primary" :disabled="busy || scanning" @click="library.openAdd()">
        <Plus />添加游戏
      </VBtn>
      <VBtn
        v-if="page === 'game'"
        color="primary"
        :disabled="manager?.saving"
        @click="manager ? manager.close() : send('close')"
      >
        <ChevronLeft />返回游戏库
      </VBtn>
    </header>
    <div class="warning" v-if="error">
      <CircleAlert />{{ error }}<button v-if="page" @click="send('refresh')">重试</button>
    </div>
    <div v-if="busy" class="empty loading">
      <VProgressCircular
        color="primary"
        size="44"
        :model-value="progress"
        :indeterminate="!progress || page === 'game'"
      />{{ page === 'game' ? '正在读取成就与统计数据…' : `正在核对游戏库… ${progress}%` }}
    </div>
    <div v-show="page === 'library' && !busy">
      <Library ref="library" :games="games" :send="send" :active="page === 'library'" :scanning="scanning" />
    </div>
    <Manager
      :key="game.revision"
      v-if="page === 'game' && game.achievements"
      ref="manager"
      :game="game"
      :send="send"
    />
  </main>
  <Transition
    ><div role="status" class="toast" v-if="toast">
      <span>{{ toast }}</span><button class="icon" aria-label="关闭提示" @click="toast = ''">
        <X />
      </button></div
  ></Transition>
</template>
