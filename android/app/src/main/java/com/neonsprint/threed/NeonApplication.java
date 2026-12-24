package com.neonsprint.threed;

import android.app.Application;
import android.os.Build;
import android.util.Log;

import java.io.File;
import java.io.FileOutputStream;
import java.io.PrintWriter;
import java.io.StringWriter;
import java.nio.charset.StandardCharsets;
import java.text.SimpleDateFormat;
import java.util.Date;
import java.util.Locale;

/**
 * Captures fatal Java/Kotlin crashes locally before Android terminates the process.
 * No crash report is uploaded automatically.
 */
public final class NeonApplication extends Application {
    private static final String TAG = "NeonCrashDiagnostics";
    private static final String FILE_NAME = "neon-last-crash.txt";
    private Thread.UncaughtExceptionHandler previousHandler;

    @Override
    public void onCreate() {
        super.onCreate();
        previousHandler = Thread.getDefaultUncaughtExceptionHandler();
        Thread.setDefaultUncaughtExceptionHandler((thread, error) -> {
            saveCrash(thread, error);
            if (previousHandler != null) {
                previousHandler.uncaughtException(thread, error);
            } else {
                android.os.Process.killProcess(android.os.Process.myPid());
                System.exit(10);
            }
        });
    }

    private void saveCrash(Thread thread, Throwable error) {
        FileOutputStream output = null;
        try {
            File directory = new File(getFilesDir(), "diagnostics");
            if (!directory.exists() && !directory.mkdirs()) {
                Log.e(TAG, "Could not create diagnostics directory");
                return;
            }

            File report = new File(directory, FILE_NAME);
            StringWriter trace = new StringWriter();
            error.printStackTrace(new PrintWriter(trace));
            String timestamp = new SimpleDateFormat("yyyy-MM-dd'T'HH:mm:ss.SSS'Z'",
                    Locale.US).format(new Date());

            String content = "Time: " + timestamp + "\n"
                    + "App: " + getPackageName() + "\n"
                    + "Version: " + getVersionName() + "\n"
                    + "Android: " + Build.VERSION.RELEASE + " (SDK " + Build.VERSION.SDK_INT + ")\n"
                    + "Device: " + Build.MANUFACTURER + " " + Build.MODEL + "\n"
                    + "Thread: " + thread.getName() + "\n\n"
                    + trace;

            output = new FileOutputStream(report, false);
            output.write(content.getBytes(StandardCharsets.UTF_8));
            output.flush();
            Log.e(TAG, "Fatal crash report saved locally: " + report.getAbsolutePath());
        } catch (Throwable loggingError) {
            Log.e(TAG, "Unable to save fatal crash report", loggingError);
        } finally {
            if (output != null) {
                try { output.close(); } catch (Exception ignored) { }
            }
        }
    }

    private String getVersionName() {
        try {
            return getPackageManager().getPackageInfo(getPackageName(), 0).versionName;
        } catch (Exception ignored) {
            return "unknown";
        }
    }
}
