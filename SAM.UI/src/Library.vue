<script setup>
import { computed, ref, watch } from 'vue'
import {
  ArrowUpRight,
  ChevronLeft,
  ChevronRight,
  Star,
  LayoutGrid,
  List,
  Search,
  X,
  Plus,
  Gamepad2,
  Layers,
  LibraryBig,
  Puzzle,
  MonitorPlay,
  Package,
  ArrowDownAZ,
  ArrowUpAZ,
  Trophy,
  History,
} from 'lucide-vue-next'
import SidenavItem from './material/SidenavItem.vue'
import Artwork from './Artwork.vue'

const props = defineProps({ games: Array, send: Function, active: Boolean, scanning: Boolean })
const query = ref(''),
  tab = ref('all'),
  reverse = ref(false),
  kind = ref('normal')
const dialog = ref(),
  appId = ref(''),
  message = ref(''),
  selected = ref(null)
const sections = { all: ['全部游戏', LibraryBig], favorites: ['收藏', Star], recent: ['最近打开', History] }
const kinds = {
  all: ['所有类型', Layers],
  normal: ['正式游戏', Gamepad2],
  demo: ['试玩版', MonitorPlay],
  mod: ['模组', Puzzle],
  junk: ['其他', Package],
}
function preference(key, initial) {
  const value = ref(initial)
  try {
    value.value = JSON.parse(localStorage.getItem(key)) ?? initial
  } catch {}
  watch(value, (v) => {
    try {
      localStorage.setItem(key, JSON.stringify(v))
    } catch {}
  })
  return value
}
const favorites = preference('favorites', []),
  recent = preference('recent', []),
  list = preference('list', false)
const catalog = computed(() => new Map(props.games.map((g) => [g.id, g])))
const byName = new Intl.Collator('zh-CN', { numeric: true })
const filtered = computed(() => {
  const term = query.value.trim().toLowerCase()
  const source =
    tab.value === 'recent' ? recent.value.map((id) => catalog.value.get(id)).filter(Boolean) : props.games
  const items = source.filter(
    (g) =>
      (kind.value === 'all' || g.kind === kind.value) &&
      (tab.value !== 'favorites' || favorites.value.includes(g.id)) &&
      (!term || `${g.name} ${g.original || ''} ${g.id}`.toLowerCase().includes(term)),
  )
  const exact = items.find((g) => String(g.id) === term)
  if (exact) return [exact]
  if (tab.value !== 'recent') items.sort((a, b) => byName.compare(a.name, b.name))
  return reverse.value ? items.reverse() : items
})
const featured = computed(
  () =>
    filtered.value.find((g) => g.id === selected.value) ||
    filtered.value.find((g) => g.id === recent.value[0]) ||
    filtered.value[0],
)
const limit = ref(60)
watch([query, kind, tab, reverse], () => {
  limit.value = 60
  window.scrollTo(0, 0)
})
function slide(direction) {
  const games = filtered.value
  const i = games.indexOf(featured.value)
  selected.value = games[(i + direction + games.length) % games.length].id
}
function favorite(id) {
  favorites.value = favorites.value.includes(id)
    ? favorites.value.filter((key) => key !== id)
    : [...favorites.value, id]
}
function remember(id) {
  recent.value = [id, ...recent.value.filter((key) => key !== id)].slice(0, 40)
  selected.value = id
}
function showAll() {
  query.value = ''
  tab.value = kind.value = 'all'
}
function openAdd() {
  appId.value = message.value = ''
  dialog.value.showModal()
}
function showError(text) {
  if (!dialog.value.open) return false
  message.value = text
  return true
}
function added(game) {
  dialog.value.close()
  kind.value = tab.value = 'all'
  query.value = String(game.id)
  selected.value = game.id
}
function submit() {
  if (!/^\d+$/.test(appId.value.trim()) || +appId.value < 1 || +appId.value > 4294967295)
    return showError('请输入有效的数字 App ID。')
  props.send('add', appId.value.trim())
}
defineExpose({ openAdd, showError, added, remember })
</script>
<template>
  <Teleport v-if="active" to="#sidenav-list">
    <p class="nav-label">我的游戏</p>
    <SidenavItem
      v-for="([name, icon], key) in sections"
      :key="key"
      :nav-text="name"
      :active="tab === key"
      @click="tab = key"
    >
      <template #icon><component :is="icon" /></template>
    </SidenavItem>
    <hr class="horizontal" />
    <p class="nav-label">游戏类型</p>
    <SidenavItem
      v-for="([name, icon], key) in kinds"
      :key="key"
      :nav-text="name"
      :active="kind === key"
      @click="kind = key"
    >
      <template #icon><component :is="icon" /></template>
    </SidenavItem>
  </Teleport>
  <Teleport v-if="active" to="#library-search">
    <label class="search"
      ><Search /><input v-model="query" type="search" placeholder="搜索游戏或 App ID" aria-label="搜索游戏"
    /></label>
  </Teleport>
  <section v-if="featured && !query.trim()" class="hero library-hero">
    <Artwork :game="featured" hero />
    <div class="hero-copy">
      <span class="eyebrow"
        ><History v-if="recent.includes(featured.id)" /><Gamepad2 v-else />{{
          recent.includes(featured.id) ? '最近打开' : '精选游戏'
        }}<i></i>App ID {{ featured.id }}</span
      >
      <h1 :title="featured.name">{{ featured.name }}</h1>
      <div class="row">
        <VBtn color="primary" @click="send('open', featured.id)"><Trophy />管理成就<ArrowUpRight /></VBtn>
        <button
          class="glass icon"
          @click="favorite(featured.id)"
          :aria-label="favorites.includes(featured.id) ? '取消收藏' : '收藏游戏'"
        >
          <Star :class="{ gold: favorites.includes(featured.id) }" />
        </button>
      </div>
    </div>
    <div v-if="filtered.length > 1" class="slider row">
      <button class="glass icon" @click="slide(-1)" aria-label="上一款"><ChevronLeft /></button
      ><button class="glass icon" @click="slide(1)" aria-label="下一款"><ChevronRight /></button>
    </div>
  </section>
  <div class="toolbar library-tools" :class="{ standalone: !featured || query.trim() }">
    <h2 class="grow">
      {{ query.trim() ? '搜索结果' : sections[tab][0] }}<small>{{ filtered.length }}</small>
    </h2>
    <div class="row controls">
      <button class="sort" :title="reverse ? '切换到正序' : '切换到倒序'" @click="reverse = !reverse">
        <ArrowUpAZ v-if="reverse" /><ArrowDownAZ v-else />{{ tab === 'recent' ? '打开时间' : '游戏名称' }}
      </button>
      <div class="toggle">
        <button class="icon" :class="{ active: !list }" @click="list = false" aria-label="网格视图">
          <LayoutGrid /></button
        ><button class="icon" :class="{ active: list }" @click="list = true" aria-label="列表视图">
          <List />
        </button>
      </div>
    </div>
  </div>
  <div :class="['cards', { list }]" v-if="filtered.length">
    <VCard tag="article" v-for="g in filtered.slice(0, limit)" :key="g.id" class="card">
      <button class="open" @click="send('open', g.id)" :title="g.original || g.name">
        <Artwork :game="g" />
        <div class="caption">
          <b>{{ g.name }}</b><span>App ID {{ g.id }}</span>
        </div>
      </button>
      <button
        class="icon star"
        :aria-label="(favorites.includes(g.id) ? '取消收藏 ' : '收藏 ') + g.name"
        @click="favorite(g.id)"
      >
        <Star :class="{ gold: favorites.includes(g.id) }" />
      </button>
    </VCard>
  </div>
  <div class="empty" v-else>
    <Gamepad2 /><b>{{
      scanning
        ? '正在查找符合条件的游戏…'
        : !games.length
          ? '游戏库为空'
          : query
            ? '没有符合条件的游戏'
            : tab === 'favorites'
              ? '还未收藏此类型的游戏'
              : tab === 'recent'
                ? '暂无此类型的打开记录'
                : '没有此类型的游戏'
    }}</b
    ><button class="outline" v-if="games.length" @click="showAll">显示全部游戏</button
    ><button class="outline" v-else-if="!scanning" @click="openAdd"><Plus />添加游戏</button>
  </div>
  <button v-if="filtered.length > limit" class="more outline" @click="limit += 60">
    加载更多 · 还剩 {{ filtered.length - limit }} 款
  </button>
  <dialog ref="dialog" @click.self="dialog.close()">
    <form @submit.prevent="submit">
      <div class="row">
        <h2 class="grow">添加游戏</h2>
        <button type="button" aria-label="关闭" class="icon" @click="dialog.close()"><X /></button>
      </div>
      <p>输入 Steam 商店链接中的数字 App ID。</p>
      <input autofocus v-model="appId" placeholder="例如 620" aria-label="App ID" inputmode="numeric" />
      <p v-if="message" class="danger">{{ message }}</p>
      <div class="actions">
        <button type="button" class="outline" @click="dialog.close()">取消</button
        ><button class="primary">添加到游戏库</button>
      </div>
    </form>
  </dialog>
</template>
