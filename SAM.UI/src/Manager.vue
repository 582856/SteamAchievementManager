<script setup>
import { ref, computed, watch } from 'vue'
import {
  Search,
  Trophy,
  ShieldCheck,
  LockKeyhole,
  Check,
  Undo2,
  ChevronDown,
  RotateCcw,
  Save,
  X,
  ChartNoAxesColumn,
  Clock3,
  Gauge,
} from 'lucide-vue-next'
import SidenavItem from './material/SidenavItem.vue'
import MiniStatisticsCard from './material/MiniStatisticsCard.vue'
import Artwork from './Artwork.vue'
const props = defineProps({ game: Object, send: Function })
const tab = ref('achievements'),
  query = ref(''),
  filter = ref('locked'),
  editing = ref(false),
  saving = ref(false)
const modal = ref(),
  pending = ref(''),
  changes = ref(new Map()),
  values = ref(new Map())
const count = computed(() => changes.value.size + values.value.size)
const unlocked = computed(() => props.game.achievements.filter((a) => a.unlocked).length)
const percent = computed(() => Math.round((100 * unlocked.value) / (props.game.achievements.length || 1)))
const isStats = computed(() => tab.value === 'stats')
const rows = computed(() => {
  const q = query.value.trim().toLowerCase()
  return props.game[tab.value].filter((item) => {
    if (q && !`${item.name} ${item.id} ${item.description || ''}`.toLowerCase().includes(q)) return false
    if (filter.value === 'changed') return (isStats.value ? values : changes).value.has(item.id)
    if (filter.value === 'unlocked') return item.unlocked
    if (filter.value === 'locked') return !item.unlocked
    return true
  })
})
const editable = computed(() => rows.value.filter((a) => !a.locked))
const checked = (a) => changes.value.get(a.id) ?? a.unlocked
function toggle(a, next) {
  if (saving.value || a.locked) return
  if (next === a.unlocked) changes.value.delete(a.id)
  else changes.value.set(a.id, next)
}
function batch(e) {
  const mode = e.target.value
  for (const item of editable.value) toggle(item, mode === 'invert' ? !checked(item) : mode === 'unlock')
  e.target.value = ''
}
function updateStat(s, value) {
  if (value === s.value) values.value.delete(s.id)
  else values.value.set(s.id, value)
}
function invalid(s) {
  if (!values.value.has(s.id)) return false
  const v = values.value.get(s.id).trim()
  return s.integer
    ? !/^[+-]?\d+$/.test(v) || +v > 2147483647 || +v < -2147483648
    : !/^[+-]?(\d+(\.\d*)?|\.\d+)(e[+-]?\d+)?$/i.test(v) || !Number.isFinite(Math.fround(+v))
}
const hasError = computed(() => props.game.stats.some(invalid))
function clear() {
  changes.value.clear()
  values.value.clear()
}
function ask(action) {
  if (saving.value) return
  if (action !== 'save' && !count.value) return props.send(action)
  pending.value = action
  modal.value.showModal()
}
function confirm() {
  modal.value.close()
  if (pending.value !== 'save') return props.send(pending.value)
  saving.value = true
  props.send(
    'save',
    JSON.stringify({
      revision: props.game.revision,
      achievements: Object.fromEntries(changes.value),
      stats: Object.fromEntries(values.value),
    }),
  )
}
watch(count, (n) => props.send('dirty', n > 0))
watch(tab, () => {
  window.scrollTo(0, 0)
  query.value = ''
  filter.value = isStats.value ? 'all' : 'locked'
})
defineExpose({
  close: () => ask('close'),
  refresh: () => ask('refresh'),
  saving,
  failed: () => (saving.value = false),
})
</script>
<template>
  <Teleport to="#sidenav-list">
    <div class="current-game">
      <Artwork :game="game" /><b :title="game.name">{{ game.name }}</b>
      <p>App ID {{ game.id }}</p>
    </div>
    <hr class="horizontal" />
    <p class="nav-label">游戏管理</p>
    <div class="tabs">
      <SidenavItem
        nav-text="成就"
        :count="game.achievements.length"
        :active="!isStats"
        @click="tab = 'achievements'"
      >
        <template #icon><Trophy /></template>
      </SidenavItem>
      <SidenavItem nav-text="统计数据" :count="game.stats.length" :active="isStats" @click="tab = 'stats'">
        <template #icon><ChartNoAxesColumn /></template>
      </SidenavItem>
    </div>
  </Teleport>
  <section class="overview" aria-label="成就概览">
    <MiniStatisticsCard title="已解锁" :value="unlocked" color="success"
      ><template #icon><Trophy /></template
    ></MiniStatisticsCard>
    <MiniStatisticsCard title="未解锁" :value="game.achievements.length - unlocked" color="orange"
      ><template #icon><LockKeyhole /></template
    ></MiniStatisticsCard>
    <MiniStatisticsCard title="解锁进度" :value="percent + '%'" color="primary">
      <template #icon><Gauge /></template>
      <VProgressLinear rounded color="primary" height="6" :model-value="percent" aria-label="成就进度" />
    </MiniStatisticsCard>
  </section>
  <VCard class="panel">
    <div class="toolbar">
      <h2 class="grow">
        {{ isStats ? '统计数据' : '成就列表' }}<small>{{ rows.length }}</small>
      </h2>
      <div class="row controls">
        <label class="search"
          ><Search /><input
            v-model="query"
            type="search"
            :placeholder="isStats ? '搜索统计项' : '搜索名称或描述'"
            aria-label="搜索条目"
        /></label>
        <label class="select"
          ><select v-model="filter" aria-label="状态筛选">
            <option value="all">全部状态</option>
            <template v-if="!isStats"
              ><option value="locked">未解锁</option>
              <option value="unlocked">已解锁</option></template
            >
            <option value="changed">已修改</option></select
          ><ChevronDown
        /></label>
        <label v-if="!isStats" class="select"
          ><select value="" @change="batch" :disabled="!editable.length || saving" aria-label="批量操作">
            <option value="" disabled>批量操作</option>
            <option value="unlock">全部解锁</option>
            <option value="lock">全部锁定</option>
            <option value="invert">反选</option></select
          ><ChevronDown
        /></label>
      </div>
    </div>
    <div class="edit-hint" v-if="isStats">
      <label><input type="checkbox" v-model="editing" />启用编辑</label
      >修改统计数据可能影响游戏进度，请确认数值后再保存。
    </div>
    <div class="table" v-if="rows.length && !isStats">
      <button
        v-for="a in rows"
        :key="a.id"
        class="entry"
        role="checkbox"
        :aria-checked="checked(a)"
        :class="{ changed: changes.has(a.id) }"
        :disabled="a.locked || saving"
        @click="toggle(a, !checked(a))"
      >
        <span class="badge" :class="{ dim: !checked(a) }"
          ><Trophy /><img
            v-if="a.icon"
            loading="lazy"
            alt=""
            :src="`https://cdn.steamstatic.com/steamcommunity/public/images/apps/${game.id}/${a.icon}`"
            @error="$event.target.remove()"
        /></span>
        <span class="info grow"
          ><b>{{ a.name }}<ShieldCheck v-if="a.locked" /></b
          ><span v-if="a.description">{{ a.description }}</span></span
        >
        <span v-if="changes.has(a.id)" class="accent">{{ checked(a) ? '待解锁' : '待锁定' }}</span>
        <span v-else-if="a.locked" class="muted">受保护</span>
        <span v-else-if="a.unlocked" class="stamp"><Clock3 v-if="a.time" />{{ a.time || '已解锁' }}</span>
        <span v-else class="muted">未解锁</span>
        <span class="check" :class="{ checked: checked(a) }"
          ><Check v-if="checked(a)" /><LockKeyhole v-else-if="a.locked"
        /></span>
      </button>
    </div>
    <div class="table" v-else-if="rows.length">
      <div class="entry" v-for="s in rows" :key="s.id" :class="{ changed: values.has(s.id) }">
        <span class="info grow"
          ><b>{{ s.name }}<ShieldCheck v-if="s.locked" /></b
          ><span>{{ s.integer ? '整数' : '小数' }}{{ s.extra === '无' ? '' : ' · ' + s.extra }}</span></span
        >
        <span class="danger" v-if="invalid(s)">数值无效</span
        ><span v-else-if="values.has(s.id)" class="muted">原值 {{ s.value }}</span>
        <input
          class="number"
          :aria-label="s.name"
          :value="values.get(s.id) ?? s.value"
          :disabled="!editing || s.locked || saving"
          @input="updateStat(s, $event.target.value)"
        />
      </div>
    </div>
    <div v-else class="empty">
      <Search />{{ game[tab].length ? '没有匹配的结果' : '此游戏暂无' + (isStats ? '统计数据' : '成就') }}
    </div>
  </VCard>
  <footer>
    <div class="bar">
      <button
        class="quiet"
        :disabled="saving || !!count"
        :title="count ? '请先保存或撤销更改' : '重置此游戏的统计数据和成就'"
        @click="send('reset')"
      >
        <RotateCcw />重置数据
      </button>
      <div class="grow"></div>
      <span class="muted">{{ hasError ? '请检查统计数值' : count ? `${count} 项待保存` : '暂无更改' }}</span>
      <button class="outline" @click="clear" :disabled="!count || saving"><Undo2 />撤销全部</button>
      <VBtn color="primary" :disabled="!count || saving || hasError" @click="ask('save')">
        <Save />{{ saving ? '正在保存…' : '保存更改' }}
      </VBtn>
    </div>
  </footer>
  <dialog ref="modal">
    <form @submit.prevent="confirm">
      <div class="row">
        <h2 class="grow">
          {{
            pending === 'close'
              ? '放弃更改并返回？'
              : pending === 'refresh'
                ? '放弃更改并刷新？'
                : '保存到 Steam？'
          }}
        </h2>
        <button type="button" class="icon" aria-label="关闭" @click="modal.close()"><X /></button>
      </div>
      <p>
        {{
          pending === 'close'
            ? '返回游戏库将丢弃所有未保存的更改。'
            : pending === 'refresh'
              ? '刷新后将丢弃所有未保存的更改。'
              : `将修改「${game.name}」的 ${changes.size} 项成就和 ${values.size} 项统计数据。`
        }}
      </p>
      <div class="actions">
        <button type="button" autofocus class="outline" @click="modal.close()">取消</button
        ><button class="primary">
          {{ pending === 'close' ? '放弃并返回' : pending === 'refresh' ? '放弃并刷新' : '确认保存' }}
        </button>
      </div>
    </form>
  </dialog>
</template>
