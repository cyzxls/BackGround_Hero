// Assets/Plugins/Android/StepBridge.java

package com.typinghero;

import android.content.Context;
import android.hardware.Sensor;
import android.hardware.SensorEvent;
import android.hardware.SensorEventListener;
import android.hardware.SensorManager;
import android.os.Handler;
import android.os.Looper;

public final class StepBridge {
    private static SensorManager manager;
    private static SensorEventListener listener;
    private static long previous = -1;
    private static long total;

    public static synchronized boolean start(Context context) {
        stop();
        manager = (SensorManager) context.getSystemService(Context.SENSOR_SERVICE);
        if (manager == null) return false;

        Sensor sensor = manager.getDefaultSensor(Sensor.TYPE_STEP_COUNTER);
        if (sensor == null) return false;

        listener = new SensorEventListener() {
            @Override public void onAccuracyChanged(Sensor sensor, int accuracy) {}

            @Override public void onSensorChanged(SensorEvent event) {
                synchronized (StepBridge.class) {
                    if (listener != this || event.values.length == 0) return;
                    long current = (long) event.values[0];
                    if (previous >= 0 && current >= previous)
                        total += current - previous;
                    previous = current;
                }
            }
        };

        boolean ok = manager.registerListener(listener, sensor,
            SensorManager.SENSOR_DELAY_NORMAL, new Handler(Looper.getMainLooper()));
        if (!ok) stop();
        return ok;
    }

    public static synchronized long read() { return total; }

    public static synchronized void stop() {
        if (manager != null && listener != null)
            manager.unregisterListener(listener);
        listener = null;
        manager = null;
        previous = -1;
        total = 0;
    }
}
