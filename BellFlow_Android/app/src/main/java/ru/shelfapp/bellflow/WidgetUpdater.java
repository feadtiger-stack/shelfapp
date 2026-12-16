package ru.shelfapp.bellflow;

import android.app.PendingIntent;
import android.appwidget.AppWidgetManager;
import android.content.ComponentName;
import android.content.Context;
import android.content.Intent;
import android.content.SharedPreferences;
import android.view.View;
import android.widget.RemoteViews;
import org.json.JSONArray;
import org.json.JSONObject;
import java.util.Calendar;

public class WidgetUpdater {
    private static final String[][] DEFAULT_LESSONS = {
        {"Математика", "08:30", "09:15"},
        {"Физика", "09:20", "10:05"},
        {"Английский язык", "10:15", "11:00"},
        {"История", "11:10", "11:55"},
        {"Литература", "12:05", "12:50"}
    };

    private static int toMin(String hhmm) {
        try {
            String[] p = hhmm.trim().split(":");
            return Integer.parseInt(p[0]) * 60 + Integer.parseInt(p[1]);
        } catch (Exception e) {
            return 0;
        }
    }

    public static void updateAll(Context ctx) {
        AppWidgetManager mgr = AppWidgetManager.getInstance(ctx);
        SharedPreferences sp = ctx.getSharedPreferences("bellflow_prefs", Context.MODE_PRIVATE);
        String bgKey = sp.getString("widget_bg", "mountains");

        Calendar cal = Calendar.getInstance();
        int nowMin = cal.get(Calendar.HOUR_OF_DAY) * 60 + cal.get(Calendar.MINUTE);

        String[][] lessons = DEFAULT_LESSONS;
        try {
            String raw = sp.getString("schedule_json", "");
            if (raw != null && raw.startsWith("[")) {
                JSONArray arr = new JSONArray(raw);
                if (arr.length() > 0) {
                    String[][] parsed = new String[arr.length()][3];
                    for (int i = 0; i < arr.length(); i++) {
                        JSONObject o = arr.getJSONObject(i);
                        parsed[i][0] = o.optString("name", "Урок " + (i + 1));
                        parsed[i][1] = o.optString("start", "08:30");
                        parsed[i][2] = o.optString("end", "09:15");
                    }
                    lessons = parsed;
                }
            }
        } catch (Exception ignored) {}

        String status = "Уроки завершены";
        String title = lessons[0][0];
        String timer = "Отдых";
        String nextStr = "Следующий: " + lessons[0][0] + " (" + lessons[0][1] + ")";
        int prog = 100;

        for (int i = 0; i < lessons.length; i++) {
            int s = toMin(lessons[i][1]);
            int e = toMin(lessons[i][2]);
            if (nowMin < s) {
                status = (i == 0) ? "До начала уроков" : "Перемена";
                title = lessons[i][0];
                int diff = s - nowMin;
                timer = diff + " мин";
                nextStr = "Далее: " + lessons[i][0] + " (" + lessons[i][1] + ")";
                prog = 20;
                break;
            } else if (nowMin >= s && nowMin < e) {
                status = "Урок " + (i + 1);
                title = lessons[i][0];
                int diff = e - nowMin;
                timer = diff + " мин";
                int dur = Math.max(1, e - s);
                prog = Math.min(100, Math.max(5, ((nowMin - s) * 100) / dur));
                nextStr = (i + 1 < lessons.length)
                    ? "Следующий: " + lessons[i + 1][0] + " (" + lessons[i + 1][1] + ")"
                    : "Последний урок на сегодня";
                break;
            }
        }

        StringBuilder sb = new StringBuilder();
        for (int i = 0; i < Math.min(5, lessons.length); i++) {
            if (i > 0) sb.append("\n");
            sb.append(i + 1).append(". ").append(lessons[i][0]).append("  ").append(lessons[i][1]).append("–").append(lessons[i][2]);
        }

        Intent openIntent = new Intent(ctx, MainActivity.class);
        PendingIntent pi = PendingIntent.getActivity(ctx, 0, openIntent, PendingIntent.FLAG_UPDATE_CURRENT | PendingIntent.FLAG_IMMUTABLE);

        int bgSq = R.drawable.widget_bg_mountains_sq;
        int bgWide = R.drawable.widget_bg_mountains_wide;
        if ("ocean".equals(bgKey)) { bgSq = R.drawable.widget_bg_ocean_sq; bgWide = R.drawable.widget_bg_ocean_wide; }
        else if ("moon".equals(bgKey)) { bgSq = R.drawable.widget_bg_moon_sq; bgWide = R.drawable.widget_bg_moon_wide; }

        // Small 2x2
        for (int id : mgr.getAppWidgetIds(new ComponentName(ctx, BellFlowWidgetSmall.class))) {
            RemoteViews rv = new RemoteViews(ctx.getPackageName(), R.layout.widget_bellflow_small);
            rv.setOnClickPendingIntent(R.id.w_root, pi);
            rv.setViewVisibility(R.id.w_bg, "glass".equals(bgKey) ? View.GONE : View.VISIBLE);
            rv.setImageViewResource(R.id.w_bg, bgSq);
            rv.setTextViewText(R.id.w_status, status);
            rv.setTextViewText(R.id.w_title, title);
            rv.setTextViewText(R.id.w_timer, timer);
            rv.setProgressBar(R.id.w_progress, 100, prog, false);
            mgr.updateAppWidget(id, rv);
        }

        // Wide 4x2
        for (int id : mgr.getAppWidgetIds(new ComponentName(ctx, BellFlowWidgetWide.class))) {
            RemoteViews rv = new RemoteViews(ctx.getPackageName(), R.layout.widget_bellflow_wide);
            rv.setOnClickPendingIntent(R.id.w_root, pi);
            rv.setViewVisibility(R.id.w_bg, "glass".equals(bgKey) ? View.GONE : View.VISIBLE);
            rv.setImageViewResource(R.id.w_bg, bgWide);
            rv.setTextViewText(R.id.w_status, "BellFlow • " + status);
            rv.setTextViewText(R.id.w_title, title);
            rv.setTextViewText(R.id.w_timer, timer);
            rv.setTextViewText(R.id.w_next, nextStr);
            rv.setProgressBar(R.id.w_progress, 100, prog, false);
            mgr.updateAppWidget(id, rv);
        }

        // Full 4x4
        for (int id : mgr.getAppWidgetIds(new ComponentName(ctx, BellFlowWidgetFull.class))) {
            RemoteViews rv = new RemoteViews(ctx.getPackageName(), R.layout.widget_bellflow_full);
            rv.setOnClickPendingIntent(R.id.w_root, pi);
            rv.setViewVisibility(R.id.w_bg, "glass".equals(bgKey) ? View.GONE : View.VISIBLE);
            rv.setImageViewResource(R.id.w_bg, bgWide);
            rv.setTextViewText(R.id.w_status, "BellFlow • " + status);
            rv.setTextViewText(R.id.w_title, title + " • " + timer);
            rv.setProgressBar(R.id.w_progress, 100, prog, false);
            rv.setTextViewText(R.id.w_schedule, sb.toString());
            mgr.updateAppWidget(id, rv);
        }
    }
}
