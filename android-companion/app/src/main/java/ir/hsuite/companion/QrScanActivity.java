package ir.hsuite.companion;

import android.Manifest;
import android.app.Activity;
import android.content.Intent;
import android.content.pm.PackageManager;
import android.graphics.Color;
import android.graphics.ImageFormat;
import android.hardware.Camera;
import android.os.Bundle;
import android.os.Handler;
import android.os.Looper;
import android.view.Gravity;
import android.view.Surface;
import android.view.SurfaceHolder;
import android.view.SurfaceView;
import android.view.WindowInsets;
import android.view.WindowManager;
import android.widget.Button;
import android.widget.FrameLayout;
import android.widget.LinearLayout;
import android.widget.TextView;
import java.io.IOException;
import java.util.List;
import java.util.concurrent.ExecutorService;
import java.util.concurrent.Executors;

/** In-process QR capture. No still pictures, disk files, network or external scanning app.
 *  Legacy preview API is intentional for the small offline companion (minSdk 26).
 */
@SuppressWarnings("deprecation")
public final class QrScanActivity extends Activity implements SurfaceHolder.Callback {
    public static final String EXTRA_RESULT = "ir.hsuite.companion.QR_RESULT";
    private static final int CAMERA_REQUEST = 41;
    private final Handler main = new Handler(Looper.getMainLooper());
    private final ExecutorService worker = Executors.newSingleThreadExecutor();
    private SurfaceView preview;
    private TextView message;
    private Camera camera;
    private boolean resumed, surfaceReady, closing;
    private int generation;

    @Override public void onCreate(Bundle saved) {
        super.onCreate(saved);
        setResult(RESULT_CANCELED);
        getWindow().addFlags(WindowManager.LayoutParams.FLAG_SECURE);
        LinearLayout root = new LinearLayout(this);
        root.setOrientation(LinearLayout.VERTICAL);
        root.setBackgroundColor(0xff081a28);
        root.setLayoutDirection(android.view.View.LAYOUT_DIRECTION_RTL);
        int padding = Math.round(14 * getResources().getDisplayMetrics().density);
        root.setPadding(padding,padding,padding,padding);
        if (android.os.Build.VERSION.SDK_INT >= 30) {
            root.setOnApplyWindowInsetsListener((v,insets)->{
                var a=insets.getInsets(WindowInsets.Type.systemBars()|WindowInsets.Type.displayCutout());
                root.setPadding(a.left+padding,a.top+padding,a.right+padding,a.bottom+padding);
                return insets;
            });
        } else root.setFitsSystemWindows(true);

        TextView title = new TextView(this);
        title.setText("اسکن کد جفت‌سازی"); title.setTextColor(Color.WHITE);
        title.setTextSize(23); title.setPadding(0,padding,0,padding);
        title.setGravity(Gravity.CENTER);
        root.addView(title,new LinearLayout.LayoutParams(-1,-2));
        message = new TextView(this);
        message.setTextColor(0xffb9dbe1); message.setTextSize(15);
        message.setGravity(Gravity.CENTER); message.setText("کد QR نمایش داده‌شده در H Suite رایانه را در تصویر قرار دهید.");
        root.addView(message,new LinearLayout.LayoutParams(-1,-2));

        FrameLayout frame = new FrameLayout(this);
        frame.setBackgroundColor(Color.BLACK);
        preview = new SurfaceView(this);
        frame.addView(preview,new FrameLayout.LayoutParams(-1,-1));
        root.addView(frame,new LinearLayout.LayoutParams(-1,0,1));
        preview.getHolder().addCallback(this);

        Button cancel = new Button(this);
        cancel.setText("انصراف و بازگشت"); cancel.setAllCaps(false);
        cancel.setMinHeight(Math.round(48 * getResources().getDisplayMetrics().density));
        cancel.setOnClickListener(v->finish());
        root.addView(cancel,new LinearLayout.LayoutParams(-1,-2));
        setContentView(root);

        if (checkSelfPermission(Manifest.permission.CAMERA) != PackageManager.PERMISSION_GRANTED)
            requestPermissions(new String[]{Manifest.permission.CAMERA}, CAMERA_REQUEST);
    }

    @Override protected void onResume() {
        super.onResume(); resumed = true; openIfReady();
    }

    @Override protected void onPause() {
        resumed = false; stopCamera(); super.onPause();
    }

    @Override protected void onDestroy() {
        closing = true; stopCamera(); worker.shutdownNow(); super.onDestroy();
    }

    @Override public void surfaceCreated(SurfaceHolder holder) {
        surfaceReady = true; openIfReady();
    }

    @Override public void surfaceChanged(SurfaceHolder holder,int format,int width,int height) {
        if (camera == null) openIfReady();
    }

    @Override public void surfaceDestroyed(SurfaceHolder holder) {
        surfaceReady = false; stopCamera();
    }

    @Override public void onRequestPermissionsResult(int request,String[] permissions,int[] grants) {
        super.onRequestPermissionsResult(request,permissions,grants);
        if (request != CAMERA_REQUEST) return;
        if (grants.length == 0 || grants[0] != PackageManager.PERMISSION_GRANTED) {
            message.setText("مجوز دوربین داده نشد. برای اتصال از ورود دستی یا کپی کد استفاده کنید.");
            return;
        }
        openIfReady();
    }

    private void openIfReady() {
        if (!resumed || !surfaceReady || closing || camera != null ||
            checkSelfPermission(Manifest.permission.CAMERA) != PackageManager.PERMISSION_GRANTED) return;

        int id = -1;
        Camera.CameraInfo ci = new Camera.CameraInfo();
        Camera opened = null;
        try {
            for (int i=0; i<Camera.getNumberOfCameras(); i++) {
                Camera.getCameraInfo(i,ci);
                if (ci.facing == Camera.CameraInfo.CAMERA_FACING_BACK) { id=i; break; }
            }
            if (id < 0) throw new IOException("Rear camera unavailable");
            opened = Camera.open(id);
            if (opened == null) throw new IOException("Camera unavailable");
            var params = opened.getParameters();
            params.setPreviewFormat(ImageFormat.NV21);
            List<Camera.Size> sizes = params.getSupportedPreviewSizes();
            Camera.Size selected = null;
            if (sizes != null) {
                for (Camera.Size s : sizes) {
                    if (s.width <= 1920 && s.height <= 1080 &&
                        (selected == null || (long)s.width*s.height > (long)selected.width*selected.height))
                        selected=s;
                }
            }
            if (selected != null) params.setPreviewSize(selected.width,selected.height);
            List<String> focus = params.getSupportedFocusModes();
            if (focus != null && focus.contains(Camera.Parameters.FOCUS_MODE_CONTINUOUS_PICTURE))
                params.setFocusMode(Camera.Parameters.FOCUS_MODE_CONTINUOUS_PICTURE);
            else if (focus != null && focus.contains(Camera.Parameters.FOCUS_MODE_AUTO))
                params.setFocusMode(Camera.Parameters.FOCUS_MODE_AUTO);
            opened.setParameters(params);
            int rotation = getWindowManager().getDefaultDisplay().getRotation();
            int degrees = rotation==Surface.ROTATION_90?90:rotation==Surface.ROTATION_180?180:rotation==Surface.ROTATION_270?270:0;
            opened.setDisplayOrientation((ci.orientation-degrees+360)%360);
            opened.setPreviewDisplay(preview.getHolder());
            camera=opened;
            opened.startPreview();
            Camera.Size actual = opened.getParameters().getPreviewSize();
            int ownGeneration=++generation;
            message.setText("کد QR رایانه را در تصویر قرار دهید.");
            if (Camera.Parameters.FOCUS_MODE_AUTO.equals(params.getFocusMode())) {
                try { opened.autoFocus((ok,c)->{}); } catch (RuntimeException ignored) {}
            }
            scanFrame(opened,actual.width,actual.height,ownGeneration);
        } catch (IOException | RuntimeException e) {
            if (opened != null && camera == null) {
                try { opened.release(); } catch (RuntimeException ignored) {}
            }
            stopCamera();
            message.setText("دوربین در دسترس نیست. پس از آزاد شدن دوربین دوباره امتحان کنید یا ورود دستی را انتخاب کنید.");
        }
    }

    private void scanFrame(Camera current,int width,int height,int ownGeneration) {
        if (!resumed || closing || camera != current || ownGeneration != generation) return;
        try {
            current.setOneShotPreviewCallback((data,source)->{
                if (closing || !resumed || camera != current || ownGeneration != generation || data==null) return;
                // The callback buffer belongs to Camera. Copy luminance only, once, for worker decode.
                byte[] luminance = java.util.Arrays.copyOf(data,Math.min(data.length,width*height));
                worker.execute(()->{
                    String valid;
                    try { valid=QrPayloadDecoder.decode(luminance,width,height); }
                    catch (RuntimeException ignored) { valid=null; }
                    final String result=valid;
                    main.post(()->{
                        if (closing || !resumed || camera!=current || ownGeneration!=generation) return;
                        if (result != null) {
                            closing=true; stopCamera();
                            setResult(RESULT_OK,new Intent().putExtra(EXTRA_RESULT,result));
                            finish();
                        } else {
                            main.postDelayed(()->scanFrame(current,width,height,ownGeneration),130);
                        }
                    });
                });
            });
        } catch (RuntimeException e) {
            stopCamera();
            message.setText("اسکن متوقف شد. لطفاً از ورود دستی استفاده کنید یا دوباره اسکن را باز کنید.");
        }
    }

    private void stopCamera() {
        ++generation;
        main.removeCallbacksAndMessages(null);
        Camera old=camera; camera=null;
        if (old != null) {
            try { old.setPreviewCallback(null); old.stopPreview(); }
            catch (RuntimeException ignored) {}
            try { old.release(); } catch (RuntimeException ignored) {}
        }
    }
}