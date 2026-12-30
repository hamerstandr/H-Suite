package ir.hsuite.companion;

import android.app.Activity;
import android.content.Context;
import android.graphics.Color;
import android.net.http.SslError;
import android.os.Build;
import android.view.*;
import android.webkit.*;
import android.widget.*;

/** No JS/native bridge, no file or content access, no insecure transport or website permissions.
 * Downloads are explicit link requests, not content/cookie extraction. */
final class SecureBrowserView {
    interface Listener {
        void download(String url); void message(String title,String body,boolean error);
    }
    private final WebView view; private final EditText address; private final Activity owner;
    private final Listener listener;
    private boolean closed;
    @SuppressWarnings("deprecation")
    SecureBrowserView(Activity owner,WebView view,EditText address,ProgressBar loading,Listener listener){
        this.owner=owner;this.view=view;this.address=address;this.listener=listener;
        WebSettings s=view.getSettings();
        s.setJavaScriptEnabled(true);s.setDomStorageEnabled(true);s.setAllowFileAccess(false);s.setAllowContentAccess(false);
        s.setAllowFileAccessFromFileURLs(false);s.setAllowUniversalAccessFromFileURLs(false);
        s.setMixedContentMode(WebSettings.MIXED_CONTENT_NEVER_ALLOW);
        s.setSupportMultipleWindows(false);s.setJavaScriptCanOpenWindowsAutomatically(false);
        s.setMediaPlaybackRequiresUserGesture(true);s.setGeolocationEnabled(false);s.setSaveFormData(false);
        s.setSafeBrowsingEnabled(true);
        CookieManager.getInstance().setAcceptThirdPartyCookies(view,false);
        view.setImportantForAutofill(View.IMPORTANT_FOR_AUTOFILL_NO_EXCLUDE_DESCENDANTS);
        view.setWebViewClient(new WebViewClient(){
            @Override public boolean shouldOverrideUrlLoading(WebView v,WebResourceRequest request){return !allowed(request.getUrl().toString());}
            @Override public boolean shouldOverrideUrlLoading(WebView v,String url){return !allowed(url);}
            @Override public WebResourceResponse shouldInterceptRequest(WebView v,WebResourceRequest request){
                String scheme=request.getUrl().getScheme();
                if("data".equalsIgnoreCase(scheme)||"blob".equalsIgnoreCase(scheme))return null;
                try{RemoteLink.navigation(request.getUrl().toString());return null;}
                catch(IllegalArgumentException e){return new WebResourceResponse("text/plain","UTF-8",403,"Blocked",java.util.Collections.emptyMap(),new java.io.ByteArrayInputStream(new byte[0]));}
            }
            @Override public void onPageStarted(WebView v,String url,android.graphics.Bitmap icon){
                if(!closed&&allowed(url)){address.setText(url);loading.setVisibility(View.VISIBLE);}
            }
            @Override public void onPageFinished(WebView v,String url){if(!closed){loading.setVisibility(View.GONE);if(allowed(url)&&!address.hasFocus())address.setText(url);}}
            @Override public void onReceivedSslError(WebView v,SslErrorHandler handler,SslError error){handler.cancel();listener.message("اتصال امن نیست","اعتبار گواهی وب‌سایت بررسی نشد؛ اتصال متوقف شد.",true);}
            @Override public void onReceivedError(WebView v,WebResourceRequest request,WebResourceError error){if(request.isForMainFrame())listener.message("صفحه باز نشد","نشانی یا اتصال اینترنت را بررسی کنید.",true);}
        });
        view.setWebChromeClient(new WebChromeClient(){
            @Override public void onProgressChanged(WebView v,int n){if(!closed){loading.setProgress(n);loading.setVisibility(n<100?View.VISIBLE:View.GONE);}}
            @Override public void onPermissionRequest(PermissionRequest request){request.deny();}
            @Override public void onGeolocationPermissionsShowPrompt(String origin,GeolocationPermissions.Callback callback){callback.invoke(origin,false,false);}
            @Override public boolean onShowFileChooser(WebView v,ValueCallback<android.net.Uri[]> callback,FileChooserParams params){callback.onReceiveValue(null);return true;}
            @Override public boolean onCreateWindow(WebView v,boolean dialog,boolean gesture,android.os.Message result){return false;}
        });
        view.setDownloadListener((url,userAgent,contentDisposition,mime,length)->{if(!closed)request(url);});
    }
    private boolean allowed(String url){try{RemoteLink.navigation(url);return true;}catch(IllegalArgumentException e){return false;}}
    void open(){
        try{String url=RemoteLink.address(address.getText().toString());address.clearFocus();
            ((android.view.inputmethod.InputMethodManager)owner.getSystemService(Context.INPUT_METHOD_SERVICE)).hideSoftInputFromWindow(address.getWindowToken(),0);
            view.loadUrl(url);
        }catch(IllegalArgumentException e){listener.message("نشانی معتبر نیست","فقط صفحهٔ عمومی HTTPS را باز کنید؛ یا عبارت را جست‌وجو کنید.",true);}
    }
    void requestCurrent(){
        String raw=address.getText().toString().trim();
        if(!raw.matches("(?i)^https?://.*"))raw=view.getUrl();
        if(raw==null){listener.message("لینکی انتخاب نشده","ابتدا پیوند مستقیم فایل را در نوار نشانی وارد کن.",true);return;}request(raw);
    }
    private void request(String value){
        try{listener.download(RemoteLink.direct(value));}
        catch(IllegalArgumentException e){listener.message("لینک قابل واگذاری نیست","فقط پیوند مستقیم عمومی و بدون پارامتر، رمز، کوکی یا توکن؛ ویدئوی محافظت‌شده قابل استخراج نیست.",true);}
    }
    boolean back(){if(view.canGoBack()){view.goBack();return true;}return false;}
    void forward(){if(view.canGoForward())view.goForward();}
    void reload(){if(view.getUrl()!=null)view.reload();}
    void close(){if(closed)return;closed=true;view.stopLoading();ViewParent parent=view.getParent();if(parent instanceof ViewGroup)((ViewGroup)parent).removeView(view);view.destroy();}
}
