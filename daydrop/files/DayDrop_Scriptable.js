// DayDrop — Виджет для iPhone (Scriptable)
// Установи приложение Scriptable из App Store, создай новый скрипт и вставь этот код.
// В параметре виджета (Parameter) можно указать свою дату: Название|2027-06-01|☀️

const raw = (args.widgetParameter || "До лета|2027-06-01|☀️").split("|");
const title = (raw[0] || "До лета").trim();
const targetStr = (raw[1] || "2027-06-01").trim();
const emoji = (raw[2] || "☀️").trim();

const now = new Date();
const target = new Date(targetStr + "T00:00:00");
let diffMs = Math.max(0, target.getTime() - now.getTime());

const totalSec = Math.floor(diffMs / 1000);
const daysTotal = Math.floor(totalSec / 86400);
const months = Math.floor(daysTotal / 30);
const weeks = Math.floor((daysTotal % 30) / 7);
const days = (daysTotal % 30) % 7;
const hours = Math.floor((totalSec % 86400) / 3600);
const mins = Math.floor((totalSec % 3600) / 60);

const w = new ListWidget();
const grad = new LinearGradient();
grad.colors = [new Color("#141b2d"), new Color("#080c16")];
grad.locations = [0, 1];
w.backgroundGradient = grad;
w.setPadding(14, 14, 14, 14);
w.url = "https://shelfapp.ru/daydrop/app/";

const top = w.addText(`${emoji} ${title}`);
top.font = Font.boldSystemFont(14);
top.textColor = new Color("#ff9f0a");
top.lineLimit = 1;

w.addSpacer(6);

const big = w.addText(daysTotal > 0 ? `${daysTotal} дн.` : "Уже сегодня!");
big.font = Font.heavySystemFont(28);
big.textColor = Color.white();

w.addSpacer(4);

const sub = w.addText(`${months} мес • ${weeks} нед • ${days} д • ${hours} ч ${mins} м`);
sub.font = Font.mediumSystemFont(11);
sub.textColor = new Color("#a1a1aa");
sub.lineLimit = 2;

w.addSpacer();

const foot = w.addText("DayDrop • shelfapp.ru");
foot.font = Font.systemFont(9);
foot.textColor = new Color("#52525b");

if (config.runsInWidget) {
  Script.setWidget(w);
} else {
  await w.presentSmall();
}
Script.complete();
