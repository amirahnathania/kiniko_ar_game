package com.kiniko.camera;

import android.annotation.SuppressLint;
import android.content.Context;
import android.graphics.ImageFormat;
import android.hardware.camera2.*;
import android.hardware.camera2.params.StreamConfigurationMap;
import android.media.Image;
import android.media.ImageReader;
import android.os.Handler;
import android.os.HandlerThread;
import android.os.SystemClock;
import android.util.Log;
import android.util.Size;
import android.util.Range;

import java.nio.ByteBuffer;
import java.util.Arrays;
import java.util.Collections;

public final class Camera2Bridge {

    private static final String TAG = "LogitechCamera2";
    private static final byte[] EMPTY = new byte[0];

    // Camera configuration
    private static final int MAX_RETRIES = 32;
    private static final long RETRY_DELAY = 250;

    // Allow approximately 30 FPS camera processing.
    private static final long MIN_FRAME_INTERVAL_MS = 30;

    // Shared camera worker for all KINIKO scenes.
    private static final Handler CAMERA_HANDLER =
        createCameraHandler();

    private static Camera2Bridge cameraOwner;

    private final Object lock = new Object();

    private volatile boolean running;
    private volatile String status = "Idle";

    private Handler handler;
    private CameraDevice device;
    private CameraDevice closingDevice;
    private CameraCaptureSession session;
    private ImageReader reader;

    private boolean opening;
    private int retryCount;

    private byte[] latest;
    private long lastFrameTime;
    private Range<Integer>[] availableFpsRanges;

    // =====================================================
    // Camera Worker
    // =====================================================

    private static Handler createCameraHandler() {

        HandlerThread worker = new HandlerThread(TAG);

        worker.start();

        return new Handler(worker.getLooper());
    }

    public String getStatus() {
        return status;
    }

    public byte[] takeFrame() {

        synchronized (lock) {

            if (latest == null) return EMPTY;

            byte[] frame = latest;

            latest = null;

            return frame;
        }
    }

    // =====================================================
    // Start Camera
    // =====================================================

    public void start(
        Context context,
        String cameraId,
        int width,
        int height
    ) {

        if (handler != null) {

            throw new IllegalStateException(
                "Create a new bridge for each start"
            );
        }

        running = true;
        retryCount = 0;

        status = "Opening Camera2 ID " + cameraId;

        final Context app =
            context.getApplicationContext();

        handler = CAMERA_HANDLER;

        handler.post(
            () -> open(app, cameraId, width, height)
        );
    }

    // =====================================================
    // Camera Retry
    // =====================================================

    private void retryOpen(
        Context context,
        String id,
        int width,
        int height
    ) {

        if (!running) return;

        if (retryCount >= MAX_RETRIES) {

            fail("Timed out waiting for camera " + id);

            return;
        }

        retryCount++;

        status = "Waiting for camera " + id +
                 " (retry " + retryCount + ")";

        Log.i(TAG, status);

        handler.postDelayed(
            () -> open(context, id, width, height),
            RETRY_DELAY
        );
    }

    // =====================================================
    // Open Camera
    // =====================================================

    @SuppressLint("MissingPermission")
    private void open(
        Context context,
        String id,
        int width,
        int height
    ) {

        if (!running) return;

        // Wait until the previous session is fully released.
        if (opening ||
            closingDevice != null ||
            (cameraOwner != null && cameraOwner != this)) {

            retryOpen(context, id, width, height);

            return;
        }

        if (device != null) return;

        cameraOwner = this;

        try {

            CameraManager manager = (CameraManager)
                context.getSystemService(
                    Context.CAMERA_SERVICE
                );

            String[] ids = manager.getCameraIdList();

            Log.i(
                TAG,
                "Available camera IDs: " +
                Arrays.toString(ids)
            );

            if (!Arrays.asList(ids).contains(id)) {

                fail("Camera ID " + id + " not found");

                return;
            }

            CameraCharacteristics chars =
                manager.getCameraCharacteristics(id);
            availableFpsRanges = chars.get(
                CameraCharacteristics.CONTROL_AE_AVAILABLE_TARGET_FPS_RANGES
            );

            Log.i(TAG, "Supported FPS ranges: " +
                Arrays.toString(availableFpsRanges));

            StreamConfigurationMap map = chars.get(
                CameraCharacteristics
                    .SCALER_STREAM_CONFIGURATION_MAP
            );

            Size[] sizes = map == null
                ? null
                : map.getOutputSizes(
                    ImageFormat.YUV_420_888
                );

            if (sizes == null ||
                !Arrays.asList(sizes).contains(
                    new Size(width, height)
                )) {

                fail(
                    "Unsupported YUV size " +
                    width + "x" + height
                );

                return;
            }

            reader = ImageReader.newInstance(
                width,
                height,
                ImageFormat.YUV_420_888,
                3
            );

            reader.setOnImageAvailableListener(
                this::onFrame,
                handler
            );

            opening = true;

            manager.openCamera(

                id,

                new CameraDevice.StateCallback() {

                    @Override
                    public void onOpened(
                        CameraDevice camera
                    ) {

                        opening = false;
                        device = camera;

                        if (!running) {

                            closeResources();

                            return;
                        }

                        retryCount = 0;

                        Log.i(
                            TAG,
                            "Camera opened: " + id
                        );

                        configure(camera);
                    }

                    @Override
                    public void onDisconnected(
                        CameraDevice camera
                    ) {

                        opening = false;
                        device = camera;

                        fail("Camera disconnected");
                    }

                    @Override
                    public void onError(
                        CameraDevice camera,
                        int error
                    ) {

                        opening = false;
                        device = camera;

                        if (running &&
                            (error == ERROR_CAMERA_IN_USE ||
                             error == ERROR_MAX_CAMERAS_IN_USE)) {

                            closeResources();

                            retryOpen(
                                context,
                                id,
                                width,
                                height
                            );

                            return;
                        }

                        fail("CameraDevice error " + error);
                    }

                    @Override
                    public void onClosed(
                        CameraDevice camera
                    ) {

                        if (closingDevice == camera) {
                            closingDevice = null;
                        }

                        if (device == camera) {
                            device = null;
                        }

                        Log.i(
                            TAG,
                            "Camera fully closed: " + id
                        );

                        releaseOwnerIfIdle();
                    }
                },

                handler
            );

        } catch (CameraAccessException e) {

            opening = false;

            if (running &&
                (e.getReason() ==
                    CameraAccessException.CAMERA_IN_USE ||
                 e.getReason() ==
                    CameraAccessException.MAX_CAMERAS_IN_USE)) {

                closeResources();

                retryOpen(
                    context,
                    id,
                    width,
                    height
                );

            } else {

                fail("Open failed: " + e);
            }

        } catch (Exception e) {

            opening = false;

            fail("Open failed: " + e);
        }
    }

    // =====================================================
    // Configure Capture Session
    // =====================================================

    private void configure(CameraDevice camera) {

        try {

            final CaptureRequest.Builder request =
                camera.createCaptureRequest(
                    CameraDevice.TEMPLATE_PREVIEW
                );

            request.addTarget(reader.getSurface());
            Range<Integer> preferredFps = new Range<>(15, 30);

            if (availableFpsRanges != null &&
                Arrays.asList(availableFpsRanges).contains(preferredFps)) {

                request.set(
                    CaptureRequest.CONTROL_AE_TARGET_FPS_RANGE,
                    preferredFps
                );

                Log.i(TAG, "AE target FPS range: " + preferredFps);

            } else {

                Log.i(TAG, "Using default camera FPS range");
            }

            camera.createCaptureSession(

                Collections.singletonList(
                    reader.getSurface()
                ),

                new CameraCaptureSession.StateCallback() {

                    @Override
                    public void onConfigured(
                        CameraCaptureSession s
                    ) {

                        if (!running) {

                            s.close();

                            return;
                        }

                        session = s;

                        try {

                            s.setRepeatingRequest(
                                request.build(),
                                null,
                                handler
                            );

                            status =
                                "Capture started; waiting for frames";

                            Log.i(TAG, status);

                        } catch (Exception e) {

                            fail(
                                "Repeating request failed: " + e
                            );
                        }
                    }

                    @Override
                    public void onConfigureFailed(
                        CameraCaptureSession s
                    ) {

                        s.close();

                        fail(
                            "Capture session configuration failed"
                        );
                    }
                },

                handler
            );

        } catch (Exception e) {

            fail("Session failed: " + e);
        }
    }

    // =====================================================
    // Frame Processing: YUV to RGBA
    // =====================================================

    private void onFrame(ImageReader source) {

        try (Image image = source.acquireLatestImage()) {

            if (image == null || !running) return;

            long now = SystemClock.elapsedRealtime();

            // Allow approximately 30 FPS camera processing.
            if (now - lastFrameTime <
                MIN_FRAME_INTERVAL_MS) return;

            synchronized (lock) {

                if (latest != null) return;
            }

            int w = image.getWidth();
            int h = image.getHeight();

            if (image.getCropRect().width() != w ||
                image.getCropRect().height() != h ||
                image.getCropRect().left != 0 ||
                image.getCropRect().top != 0) {

                fail("Unexpected cropped YUV image");

                return;
            }

            Image.Plane[] p = image.getPlanes();

            ByteBuffer yb = p[0].getBuffer();
            ByteBuffer ub = p[1].getBuffer();
            ByteBuffer vb = p[2].getBuffer();

            int y0 = yb.position();
            int u0 = ub.position();
            int v0 = vb.position();

            int yr = p[0].getRowStride();
            int ur = p[1].getRowStride();
            int vr = p[2].getRowStride();

            int yp = p[0].getPixelStride();
            int up = p[1].getPixelStride();
            int vp = p[2].getPixelStride();

            byte[] rgba = new byte[w * h * 4];

            for (int y = 0; y < h; y++) {

                // Android top-left to Unity bottom-left.
                int dst = (h - 1 - y) * w * 4;

                int yi = y0 + y * yr;
                int ui = u0 + (y / 2) * ur;
                int vi = v0 + (y / 2) * vr;

                for (int x = 0; x < w; x++) {

                    int yy = Math.max(
                        0,
                        (yb.get(yi + x * yp) & 255) - 16
                    );

                    int u = (
                        ub.get(ui + (x / 2) * up) & 255
                    ) - 128;

                    int v = (
                        vb.get(vi + (x / 2) * vp) & 255
                    ) - 128;

                    int a = 298 * yy;

                    rgba[dst++] = (byte) clip(
                        (a + 409 * v + 128) >> 8
                    );

                    rgba[dst++] = (byte) clip(
                        (a - 100 * u - 208 * v + 128) >> 8
                    );

                    rgba[dst++] = (byte) clip(
                        (a + 516 * u + 128) >> 8
                    );

                    rgba[dst++] = (byte) 255;
                }
            }

            synchronized (lock) {

                if (!running) return;

                latest = rgba;
            }

            if (!status.startsWith("Streaming")) {

                Log.i(
                    TAG,
                    "First RGBA frame: " + w + "x" + h
                );
            }

            status = "Streaming " + w + "x" + h;

            lastFrameTime = now;

        } catch (Exception e) {

            if (running) {

                fail("Frame conversion failed: " + e);
            }
        }
    }

    private static int clip(int value) {

        return Math.max(
            0,
            Math.min(255, value)
        );
    }

    // =====================================================
    // Error Handling
    // =====================================================

    private void fail(String message) {

        if (running) {

            status = "ERROR: " + message;

            Log.e(TAG, status);
        }

        running = false;

        closeResources();
    }

    // =====================================================
    // Camera Ownership
    // =====================================================

    private void releaseOwnerIfIdle() {

        if (!opening &&
            device == null &&
            closingDevice == null &&
            cameraOwner == this) {

            cameraOwner = null;

            Log.i(
                TAG,
                "Camera ownership released"
            );
        }
    }

    // =====================================================
    // Release Resources
    // =====================================================

    private void closeResources() {

        if (session != null) {

            session.close();

            session = null;
        }

        if (device != null) {

            closingDevice = device;

            device = null;

            closingDevice.close();
        }

        if (reader != null) {

            reader.close();

            reader = null;
        }

        synchronized (lock) {

            latest = null;
        }

        releaseOwnerIfIdle();
    }

    // =====================================================
    // Stop Camera
    // =====================================================

    public void stop() {

        running = false;

        Handler h = handler;

        if (h != null) {

            h.post(() -> {

                Log.i(
                    TAG,
                    "Closing camera session"
                );

                closeResources();
            });
        }
    }
}