<script setup>
import { Trophy } from 'lucide-vue-next'
defineProps({ preview: Boolean, connected: Boolean })
</script>
<template>
  <aside class="sidenav" id="sidenav-main">
    <div class="sidenav-header">
      <div class="navbar-brand">
        <span class="brand-mark"><Trophy /></span>
        <div>
          <b>SAM</b>
          <p>Steam 成就管理器</p>
        </div>
      </div>
    </div>
    <hr class="horizontal" />
    <nav id="sidenav-list" aria-label="侧栏导航"></nav>
    <div class="online" v-if="connected || preview">
      <i :class="{ preview }"></i>{{ preview ? '界面预览 · 示例数据' : 'Steam 已连接' }}
    </div>
  </aside>
</template>
