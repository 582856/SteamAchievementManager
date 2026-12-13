// Only imported by the development server. No Steam client is used.
export function createPreview(receive) {
  const games = [
    [1245620, '艾尔登法环', 'ELDEN RING'],
    [1091500, '赛博朋克 2077', 'Cyberpunk 2077'],
    [1086940, '博德之门 3', 'Baldur’s Gate 3'],
    [1145360, '黑帝斯', 'Hades'],
    [367520, '空洞骑士', 'Hollow Knight'],
    [620, '传送门 2', 'Portal 2'],
    [413150, '星露谷物语', 'Stardew Valley'],
    [1174180, '荒野大镖客：救赎 2', 'Red Dead Redemption 2'],
    [570, '刀塔 2', 'Dota 2'],
    [292030, '巫师 3：狂猎', 'The Witcher 3'],
    [105600, '泰拉瑞亚', 'Terraria'],
    [814380, '只狼：影逝二度', 'Sekiro'],
    [730, '反恐精英 2', 'Counter-Strike 2'],
    [632360, '雨中冒险 2', 'Risk of Rain 2'],
    [220, '半衰期 2', 'Half-Life 2'],
    [588650, '死亡细胞', 'Dead Cells'],
    [480, 'Spacewar', 'Spacewar', 'demo'],
  ].map(([id, name, original, kind = 'normal']) => ({ id, name, original, kind }))
  let active
  const states = new Map()
  function show() {
    if (!active) return receive({ type: 'library', games })
    if (!states.has(active.id))
      states.set(active.id, {
        type: 'game',
        revision: 1,
        achievements: [
          '初次启程',
          '穿越迷雾',
          '无畏挑战',
          '遗迹探索者',
          '最后的守护者',
          '寻宝之旅',
          '圆满结局',
          '新的开始',
        ].map((name, i) => ({
          id: 'a' + i,
          name,
          description: [
            '完成第一段旅程。',
            '抵达迷雾深处的营地。',
            '首次击败区域首领。',
            '探索所有遗迹。',
            '完成守护者的试炼。',
            '收集所有隐藏道具。',
            '完成主线任务。',
            '开启第二段旅程。',
          ][i],
          unlocked: i < 3,
          time: i < 3 ? '2026-12-07 20:0' + i : '',
          locked: i === 3,
        })),
        stats: ['战斗胜利次数', '探索进度', '累计游玩时间'].map((name, i) => ({
          id: 's' + i,
          name,
          value: ['18', '42.5', '186'][i],
          integer: i !== 1,
          locked: i === 2,
          extra: ['只能增加', '无', '受保护'][i],
        })),
      })
    receive({ type: 'loading', page: 'game', ...active })
    states.get(active.id).revision++
    receive(structuredClone(states.get(active.id)))
  }
  return (action, data) => {
    if (action === 'open') {
      active = games.find((g) => g.id === data)
      receive({ type: 'opened', id: data })
    }
    if (action === 'close') active = null
    if (action === 'add') {
      const game = games.find((g) => g.id === +data)
      return receive(game ? { type: 'added', game } : { type: 'error', message: '预览中仅可添加示例游戏。' })
    }
    if (action === 'save') {
      const patch = JSON.parse(data),
        state = states.get(active.id)
      for (const a of state.achievements) a.unlocked = patch.achievements[a.id] ?? a.unlocked
      for (const s of state.stats) s.value = patch.stats[s.id] ?? s.value
      receive({ type: 'saved', message: '已更新示例数据。' })
    }
    if (action === 'reset' && window.confirm('重置当前示例数据？')) states.delete(active.id)
    if (action !== 'dirty') show()
  }
}
