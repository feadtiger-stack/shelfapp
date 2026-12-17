// BellFlow — виджет расписания для iPhone (Scriptable)
// Работает на Главном экране (Small / Medium) и на Экране блокировки (Lock Screen)

const START_HOUR = 8;
const START_MIN = 30;
const LESSON_MIN = 45;
const BREAK_MIN = 10;

const SCHEDULE = {
  1: ["Математика", "Русский язык", "Физика", "История", "Английский", "Информатика"],
  2: ["Литература", "Математика", "Химия", "Биология", "Физкультура"],
  3: ["Физика", "Информатика", "Русский язык", "География", "Английский"],
  4: ["Математика", "История", "Литература", "Химия", "Физкультура"],
  5: ["Русский язык", "Математика", "Биология", "География", "Английский"],
  6: ["Информатика", "Математика", "Физика"]
};

function fmt(m) {
  return String(Math.floor(m / 60)).padStart(2, "0") + ":" + String(m % 60).padStart(2, "0");
}

function getStatus() {
  const now = new Date();
  const lessons = SCHEDULE[now.getDay()] || [];
  if (!lessons.length) return { badge: "Свободно", title: "Сегодня уроков нет", sub: "Можно отдыхать" };
  let cur = START_HOUR * 60 + START_MIN;
  const slots = lessons.map((name, i) => {
    const s = cur, e = cur + LESSON_MIN; cur = e + BREAK_MIN;
    return { idx: i + 1, name, s, e };
  });
  const nowM = now.getHours() * 60 + now.getMinutes();
  if (nowM < slots[0].s) return { badge: "Скоро урок", title: slots[0].name, sub: `В ${fmt(slots[0].s)} (через ${slots[0].s - nowM} мин)` };
  if (nowM >= slots[slots.length - 1].e) return { badge: "Завершено", title: "Уроки закончились", sub: "На сегодня всё" };
  for (let i = 0; i < slots.length; i++) {
    if (nowM >= slots[i].s && nowM < slots[i].e) {
      const next = slots[i + 1] ? `Дальше: ${slots[i + 1].name}` : "Последний урок";
      return { badge: `Урок ${slots[i].idx} • до ${fmt(slots[i].e)}`, title: slots[i].name, sub: `Осталось ${slots[i].e - nowM} мин • ${next}` };
    }
    if (slots[i + 1] && nowM >= slots[i].e && nowM < slots[i + 1].s) {
      return { badge: "Перемена", title: `Дальше: ${slots[i + 1].name}`, sub: `До звонка ${slots[i + 1].s - nowM} мин (${fmt(slots[i + 1].s)})` };
    }
  }
  return { badge: "BellFlow", title: "Ожидание", sub: "" };
}

const THEME = "mountains"; // "mountains" | "ocean" | "moon" | "glass"
const THEMES = {
  mountains: ["#2b1a24", "#101829", "#ff8c5a"],
  ocean: ["#133b4d", "#0e1a2b", "#5ac8fa"],
  moon: ["#0a0d14", "#181e2c", "#cbd5e1"],
  glass: ["#18294d", "#0c1424", "#5ac8fa"]
};
const th = THEMES[THEME] || THEMES.glass;

const st = getStatus();
const w = new ListWidget();
w.url = "https://shelfapp.ru/bellflow/app/";
w.refreshAfterDate = new Date(Date.now() + 60 * 1000);

if (config.widgetFamily === "accessoryInline") {
  w.addText(`${st.title} • ${st.badge}`);
} else if (config.widgetFamily === "accessoryRectangular") {
  const t1 = w.addText(st.badge); t1.font = Font.semiboldSystemFont(11); t1.textOpacity = 0.78;
  const t2 = w.addText(st.title); t2.font = Font.boldSystemFont(14); t2.lineLimit = 1;
  const t3 = w.addText(st.sub); t3.font = Font.systemFont(11); t3.lineLimit = 1;
} else {
  const g = new LinearGradient();
  g.colors = [new Color(th[0]), new Color(th[1])];
  g.locations = [0, 1];
  w.backgroundGradient = g;
  w.setPadding(14, 16, 14, 16);
  const b = w.addText(st.badge.toUpperCase()); b.font = Font.semiboldSystemFont(10); b.textColor = new Color(th[2]);
  w.addSpacer(4);
  const t = w.addText(st.title); t.font = Font.boldSystemFont(17); t.textColor = Color.white(); t.lineLimit = 2;
  w.addSpacer(4);
  const s = w.addText(st.sub); s.font = Font.systemFont(12); s.textColor = new Color("#dbeafe"); s.lineLimit = 2;
}

if (config.runsInWidget) Script.setWidget(w);
else await w.presentMedium();
Script.complete();
