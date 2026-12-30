package ir.hsuite.companion;

import android.app.Activity;
import android.content.Context;
import android.net.http.SslError;
import android.view.*;
import android.webkit.*;
import android.widget.*;

/** No JS/native bridge, file or content access, no insecure transport or website permissions.
 * Downloads are explicit link requests, not page/cookie/credential extraction. */
final class SecureBrowserView {
    interface Listener {
        void download(String url); void message(String title,String body,boolean error);
        void updated(SecureBrowserView tab); void visited(String url); void crashed(SecureBrowserView tab);
    }
    private final WebView view; private final EditText address; private final Activity owner;
    private final Listener listener;
    private boolean closed,active,loading,failed,desktop;
    private String title="",error="",lastRequested;
    private int progress;
    @SuppressWarnings("deprecation")
    SecureBrowserView(Activity owner,WebView view,EditText address,Listener listener){
        this.owner=owner;this.view=view;this.address=address;this.listener=listener;
        WebSettings s=view.getSettings();
        s.setJavaScriptEnabled(true);s.setDomStorageEnabled(true);s.setAllowFileAccess(false);s.setAllowContentAccess(false);
        s.setAllowFileAccessFromFileURLs(false);s.setAllowUniversalAccessFromFileURLs(false);
        s.setMixedContentMode(WebSettings.MIXED_CONTENT_NEVER_ALLOW);
        s.setSupportMultipleWindows(false);s.setJavaScriptCanOpenWindowsAutomatically(false);
        s.setMediaPlaybackRequiresUserGesture(true);s.setGeolocationEnabled(false);s.setSaveFormData(false);
        s.setSafeBrowsingEnabled(true);
        s.setSupportZoom(true);s.setBuiltInZoomControls(true);s.setDisplayZoomControls(false);s.setUseWideViewPort(true);s.setLoadWithOverviewMode(true);
        CookieManager.getInstance().setAcceptThirdPartyCookies(view,false);
        view.setImportantForAutofill(View.IMPORTANT_FOR_AUTOFILL_NO_EXCLUDE_DESCENDANTS);
        view.setSaveEnabled(false);
        view.setWebViewClient(new WebViewClient(){
            @Override public boolean shouldOverrideUrlLoading(WebView v,WebResourceRequest request){
                boolean permitted=allowed(request.getUrl().toString());
                if(!permitted&&request.isForMainFrame()&&active&&!closed)listener.message("پیوند قابل باز کردن نیست","برای امنیت، فقط نشانی عمومی HTTPS در مرورگر باز می‌شود.",true);
                return !permitted;
            }
            @Override public boolean shouldOverrideUrlLoading(WebView v,String url){return !allowed(url);}
            @Override public WebResourceResponse shouldInterceptRequest(WebView v,WebResourceRequest request){
                String scheme=request.getUrl().getScheme();
                if("data".equalsIgnoreCase(scheme)||"blob".equalsIgnoreCase(scheme))return null;
                try{RemoteLink.navigation(request.getUrl().toString());return null;}
                catch(IllegalArgumentException e){return new WebResourceResponse("text/plain","UTF-8",403,"Blocked",java.util.Collections.emptyMap(),new java.io.ByteArrayInputStream(new byte[0]));}
            }
            @Override public void onPageStarted(WebView v,String url,android.graphics.Bitmap icon){
                if(!closed){failed=false;error="";title="";if(allowed(url))lastRequested=url;loading=true;progress=0;if(active&&allowed(url)&&!address.hasFocus())address.setText(url);notifyUpdated();}
            }
            @Override public void onPageFinished(WebView v,String url){
                if(!closed){loading=false;progress=100;if(active&&allowed(url)&&!address.hasFocus())address.setText(url);if(!failed&&active&&allowed(url))listener.visited(url);notifyUpdated();}
            }
            @Override public void doUpdateVisitedHistory(WebView v,String url,boolean reload){if(!closed){if(active&&!address.hasFocus()&&allowed(url))address.setText(url);notifyUpdated();}}
            @Override public void onReceivedSslError(WebView v,SslErrorHandler handler,SslError error){handler.cancel();fail("اعتبار HTTPS تأیید نشد. هشدار امنیتی نادیده گرفته نشد.");}
            @Override public void onReceivedError(WebView v,WebResourceRequest request,WebResourceError error){if(request.isForMainFrame())fail("این صفحه باز نشد؛ اینترنت گوشی و نشانی را بررسی و دوباره تلاش کن.");}
            @Override public void onReceivedHttpError(WebView v,WebResourceRequest request,WebResourceResponse response){if(request.isForMainFrame())fail("صفحه پاسخ معتبر نداد (HTTP "+response.getStatusCode()+").");}
            @Override public boolean onRenderProcessGone(WebView v,RenderProcessGoneDetail detail){if(!closed){closed=true;ViewParent p=v.getParent();if(p instanceof ViewGroup)((ViewGroup)p).removeView(v);v.destroy();listener.crashed(SecureBrowserView.this);}return true;}
        });
        view.setWebChromeClient(new WebChromeClient(){
            @Override public void onProgressChanged(WebView v,int n){if(!closed&&!failed){progress=Math.min(100,Math.max(0,n));loading=progress<100;notifyUpdated();}}
            @Override public void onReceivedTitle(WebView v,String value){if(!closed){title=cleanTitle(value);notifyUpdated();}}
            @Override public void onPermissionRequest(PermissionRequest request){request.deny();}
            @Override public void onGeolocationPermissionsShowPrompt(String origin,GeolocationPermissions.Callback callback){callback.invoke(origin,false,false);}
            @Override public boolean onShowFileChooser(WebView v,ValueCallback<android.net.Uri[]> callback,FileChooserParams params){callback.onReceiveValue(null);return true;}
            @Override public boolean onCreateWindow(WebView v,boolean dialog,boolean gesture,android.os.Message result){return false;}
        });
        view.setDownloadListener((url,userAgent,contentDisposition,mime,length)->{if(active&&!closed)request(url);});
    }
    private static String cleanTitle(String value){if(value==null)return "";String t=value.replaceAll("[\\p{Cntrl}\\u202a-\\u202e\\u2066-\\u2069]","").trim();return t.length()>80?t.substring(0,80):t;}
    private void fail(String detail){if(!closed){failed=true;loading=false;error=detail;notifyUpdated();}}
    private boolean allowed(String url){try{RemoteLink.navigation(url);return true;}catch(IllegalArgumentException e){return false;}}
    private void notifyUpdated(){if(active&&!closed)listener.updated(this);}
    WebView view(){return view;}
    String url(){if(closed)return null;String value=view.getUrl();return allowed(value)?value:null;}
    String title(){return title;} String error(){return error;}
    boolean loading(){return loading;} int progress(){return progress;} boolean desktop(){return desktop;}
    boolean canBack(){return !closed&&view.canGoBack();} boolean canForward(){return !closed&&view.canGoForward();}
    void active(boolean selected){
        if(closed)return;active=selected;
        if(selected){view.onResume();address.setText(url()==null?"":url());notifyUpdated();}
        else{view.onPause();clearFind();}
    }
    void pause(){if(!closed)view.onPause();}
    void resume(){if(!closed&&active)view.onResume();}
    void open(){try{load(RemoteLink.address(address.getText().toString()));}catch(IllegalArgumentException e){listener.message("نشانی معتبر نیست","یک نشانی عمومی HTTPS یا عبارت جست‌وجو وارد کن.",true);}}
    void load(String value){
        String url=RemoteLink.navigation(value);if(closed)return;
        address.clearFocus();((android.view.inputmethod.InputMethodManager)owner.getSystemService(Context.INPUT_METHOD_SERVICE)).hideSoftInputFromWindow(address.getWindowToken(),0);
        lastRequested=url;failed=false;error="";loading=true;progress=0;if(active)address.setText(url);view.loadUrl(url);notifyUpdated();
    }
    void requestCurrent(boolean onStart){
        String raw=address.getText().toString().trim();
        if(raw.isEmpty()&&!onStart)raw=url();
        if(raw==null||raw.isEmpty()){listener.message("لینک دانلود وارد کن","یک لینک مستقیم عمومی را باز یا در کادر بالا وارد کن.",true);return;}request(raw);
    }
    private void request(String value){
        try{listener.download(RemoteLink.direct(value));}
        catch(IllegalArgumentException e){listener.message("لینک قابل واگذاری نیست","فقط لینک مستقیم عمومی و بدون پارامتر، توکن یا محتوای محافظت‌شده قابل دانلود است.",true);}
    }
    boolean back(){if(canBack()){view.goBack();return true;}return false;}
    void forward(){if(canForward())view.goForward();}
    void reload(){if(closed)return;if(failed&&lastRequested!=null){load(lastRequested);return;}if(url()!=null){failed=false;error="";view.reload();notifyUpdated();}}
    void reloadOrStop(){if(loading&&!closed){view.stopLoading();loading=false;notifyUpdated();}else reload();}
    void desktop(boolean enable){
        if(closed||desktop==enable)return;desktop=enable;
        WebSettings settings=view.getSettings();settings.setUserAgentString(enable?WebSettings.getDefaultUserAgent(owner).replace(" Mobile","").replaceAll("Android [^;)]*","Linux x86_64"):null);
        reload();
    }
    void find(String value,WebView.FindListener callback){if(!closed){view.setFindListener(callback);view.findAllAsync(value);}}
    void findNext(boolean forward){if(!closed)view.findNext(forward);}
    void clearFind(){if(!closed){view.setFindListener(null);view.clearMatches();}}
    void close(){if(closed)return;closed=true;view.stopLoading();ViewParent parent=view.getParent();if(parent instanceof ViewGroup)((ViewGroup)parent).removeView(view);view.destroy();}
}
