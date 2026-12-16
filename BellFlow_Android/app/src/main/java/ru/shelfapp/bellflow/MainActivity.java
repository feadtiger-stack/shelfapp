package ru.shelfapp.bellflow;

import android.annotation.SuppressLint;
import android.content.Context;
import android.content.SharedPreferences;
import android.os.Bundle;
import android.webkit.JavascriptInterface;
import android.webkit.WebSettings;
import android.webkit.WebView;
import android.webkit.WebViewClient;
import androidx.appcompat.app.AppCompatActivity;

public class MainActivity extends AppCompatActivity {
    private WebView webView;

    @SuppressLint("SetJavaScriptEnabled")
    @Override
    protected void onCreate(Bundle savedInstanceState) {
        super.onCreate(savedInstanceState);
        webView = new WebView(this);
        WebSettings ws = webView.getSettings();
        ws.setJavaScriptEnabled(true);
        ws.setDomStorageEnabled(true);
        ws.setAllowFileAccess(true);
        webView.setBackgroundColor(0xFF10192B);
        webView.setWebViewClient(new WebViewClient());
        webView.addJavascriptInterface(new AndroidBridge(this), "AndroidBridge");
        setContentView(webView);
        webView.loadUrl("file:///android_asset/www/index.html");
        WidgetUpdater.updateAll(this);
    }

    @Override
    public void onBackPressed() {
        if (webView != null && webView.canGoBack()) {
            webView.goBack();
        } else {
            super.onBackPressed();
        }
    }

    public static class AndroidBridge {
        private final Context ctx;
        AndroidBridge(Context c) { this.ctx = c.getApplicationContext(); }

        @JavascriptInterface
        public void syncSchedule(String json) {
            SharedPreferences sp = ctx.getSharedPreferences("bellflow_prefs", Context.MODE_PRIVATE);
            sp.edit().putString("schedule_json", json).apply();
            WidgetUpdater.updateAll(ctx);
        }

        @JavascriptInterface
        public void setWidgetTheme(String theme) {
            SharedPreferences sp = ctx.getSharedPreferences("bellflow_prefs", Context.MODE_PRIVATE);
            sp.edit().putString("widget_bg", theme).apply();
            WidgetUpdater.updateAll(ctx);
        }
    }
}
