import type en from '../en/planner'

export default {
  eyebrow: 'AI 規劃助手',
  title: '✨ 用 AI 規劃',
  startOver: '重新開始',
  close: '關閉',
  intro: {
    newTrip:
      '告訴我你想去哪裡、什麼時候出發、喜歡什麼，我會建立行程並安排好每一天。按下{action}之前不會儲存任何內容。用任何語言問我，我都會用同樣的語言回答。',
    trip: '告訴我你想要什麼樣的旅程，我會推薦真實的地點和時間。按下{action}之前不會更動任何內容。用任何語言問我，我都會用同樣的語言回答。',
  },
  examples: {
    trip: [
      '空白的日子幫我排美食和博物館',
      '第 1 天排輕鬆一點，不要太早出門',
      '第 2 天在飯店附近加一個知名景點',
    ],
    newTrip: [
      '12 月去京都玩 4 天，喜歡寺廟和美食',
      '下個月去東京玩 3 天',
      '春天去首爾 5 天，想逛街和吃韓式料理',
    ],
  },
  thinking: '規劃中…',
  proposal: '建議的變更',
  activities: '活動',
  proposedChanges: '建議的變更',
  discard: '捨棄',
  apply: '套用',
  applyChanges: '套用 {changes}',
  applying: '套用中...',
  createTrip: '建立行程',
  creating: '建立中...',
  dismiss: '關閉',
  placeholder: {
    newTrip: '例如：12 月去京都 4 天，喜歡美食和寺廟',
    trip: '例如：第 2 天排輕鬆一點，再加一間拉麵店',
  },
  messageLabel: '傳訊息給 AI 規劃助手',
  send: '傳送',
  button: {
    open: '用 AI 規劃',
    close: '關閉 AI 規劃助手',
    closeShort: '關閉',
  },
  changes: '{n} 項變更 | {n} 項變更',
  days: '{n} 天 | {n} 天',
  day: '第 {n} 天',
  verbs: {
    add: '新增',
    move: '移動',
    remove: '移除',
  },
  applied: '已將 {changes}套用到你的行程。',
  created: '已建立「{name}」。想調整任何地方都可以跟我說。',
} satisfies typeof en
