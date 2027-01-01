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
        void updated(SecureBrowserView tab); void visited(String url); void crashed(SecureBrowserView tab); boolean popup(android.os.Message result);
    }
    private final WebView view; private final EditText address; private final Activity owner;
    private final Listener listener;
    private boolean closed,active,loading,failed,desktop;
    private String title="",error="",lastRequested;
    private int progress;
    private final DownloadGesture downloadGesture=new DownloadGesture();
    private float tapX,tapY;
    private long tapStart;
    private boolean tapEligible;
    private final NavigationDeadline navigation=new NavigationDeadline();
    private final android.os.Handler deadlineHandler=new android.os.Handler(android.os.Looper.getMainLooper());
    private Runnable deadlineTask;
    @SuppressWarnings("deprecation")
    SecureBrowserView(Activity owner,WebView view,EditText address,Listener listener){
        this.owner=owner;this.view=view;this.address=address;this.listener=listener;
        WebSettings s=view.getSettings();
        s.setJavaScriptEnabled(true);s.setDomStorageEnabled(true);s.setAllowFileAccess(false);s.setAllowContentAccess(false);
        s.setAllowFileAccessFromFileURLs(false);s.setAllowUniversalAccessFromFileURLs(false);
        s.setMixedContentMode(WebSettings.MIXED_CONTENT_NEVER_ALLOW);
        s.setSupportMultipleWindows(true);s.setJavaScriptCanOpenWindowsAutomatically(false);
        s.setMediaPlaybackRequiresUserGesture(true);s.setGeolocationEnabled(false);s.setSaveFormData(false);
        s.setSafeBrowsingEnabled(true);
        s.setSupportZoom(true);s.setBuiltInZoomControls(true);s.setDisplayZoomControls(false);s.setUseWideViewPort(true);s.setLoadWithOverviewMode(true);
        CookieManager.getInstance().setAcceptThirdPartyCookies(view,false);
        view.setImportantForAutofill(View.IMPORTANT_FOR_AUTOFILL_NO_EXCLUDE_DESCENDANTS);
        view.setSaveEnabled(false);
        // Native touch provenance covers WebView download callbacks where the
        // main-frame gesture flag is absent. No JS, resource interception or
        // credential extraction. A drag, long press or multitouch is not a tap.
        view.setOnTouchListener((v,event)->{
            if(!active||closed){downloadGesture.clear();return false;}
            switch(event.getActionMasked()){
                case MotionEvent.ACTION_DOWN:
                    downloadGesture.clear();tapEligible=true;tapX=event.getX();tapY=event.getY();tapStart=event.getEventTime();break;
                case MotionEvent.ACTION_MOVE:
                    float slop=ViewConfiguration.get(owner).getScaledTouchSlop();
                    if(Math.abs(event.getX()-tapX)>slop||Math.abs(event.getY()-tapY)>slop)tapEligible=false;break;
                case MotionEvent.ACTION_POINTER_DOWN:case MotionEvent.ACTION_CANCEL:
                    tapEligible=false;downloadGesture.clear();break;
                case MotionEvent.ACTION_UP:
                    if(tapEligible&&event.getEventTime()-tapStart<=ViewConfiguration.getLongPressTimeout()&&Math.abs(event.getX()-tapX)<=ViewConfiguration.get(owner).getScaledTouchSlop()&&Math.abs(event.getY()-tapY)<=ViewConfiguration.get(owner).getScaledTouchSlop()){
                        // WebView's native hit-test exposes an actual visible
                        // tapped anchor. Intercept this exact first-party link
                        // before any network redirect, not its later signed CDN.
                        WebView.HitTestResult hit=view.getHitTestResult();
                        String official=hit!=null&&hit.getType()==WebView.HitTestResult.SRC_ANCHOR_TYPE?
                            RemoteLink.officialEpisodeDownload(url(),hit.getExtra()):null;
                        if(official!=null){
                            tapEligible=false;downloadGesture.clear();
                            MotionEvent cancel=MotionEvent.obtain(event);
                            try{cancel.setAction(MotionEvent.ACTION_CANCEL);view.onTouchEvent(cancel);}finally{cancel.recycle();}
                            request(official);return true;
                        }
                        downloadGesture.tap(url(),android.os.SystemClock.uptimeMillis());
                    }
                    tapEligible=false;break;
            }
            return false;
        });
        // Explicit long-press action for visible HTML anchors only. Text links
        // are otherwise ordinary browser navigation. The native confirmation
        // dialog handles Start/Cancel; no automatic network request is made.
        view.setOnLongClickListener(v->{
            if(!active||closed)return false;
            WebView.HitTestResult hit=view.getHitTestResult();
            if(hit==null||hit.getType()!=WebView.HitTestResult.SRC_ANCHOR_TYPE)return false;
            String chosen=RemoteLink.officialEpisodeDownload(url(),hit.getExtra());
            if(chosen==null&&RemoteLink.explicitDownloadTarget(hit.getExtra()))chosen=hit.getExtra();
            if(chosen==null&&RemoteLink.explicitTextTarget(hit.getExtra()))chosen=hit.getExtra();
            if(chosen==null)return false;
            tapEligible=false;downloadGesture.clear();request(chosen);return true;
        });
        view.setWebViewClient(new WebViewClient(){
            @Override public boolean shouldOverrideUrlLoading(WebView v,WebResourceRequest request){
                boolean permitted=allowed(request.getUrl().toString());
                if(!permitted&&request.isForMainFrame()&&active&&!closed)listener.message("پیوند قابل باز کردن نیست","برای امنیت، فقط نشانی عمومی HTTPS در مرورگر باز می‌شود.",true);
                if(!permitted||!request.isForMainFrame()||closed)return !permitted;
                String url=request.getUrl().toString();
                // Download links are handed off only after a real user gesture;
                // never inspect subresources or automatically capture player traffic.
                if(active&&request.hasGesture()&&!request.isRedirect()){
                    String official=RemoteLink.officialEpisodeDownload(url(),url);
                    if(official!=null){downloadGesture.clear();request(official);return true;}
                    if(RemoteLink.explicitDownloadTarget(url)){downloadGesture.clear();request(url);return true;}
                }
                // A first-party callback may omit hasGesture for a scripted
                // navigation triggered by the tap. Never accept a redirect.
                if(active&&!request.isRedirect()){
                    String official=downloadGesture.takeOfficial(url,android.os.SystemClock.uptimeMillis());
                    if(official!=null){request(official);return true;}
                }
                if(navigation.stopped()&&!request.hasGesture())return true;
                if(!navigation.running()&&!navigation.stopped()&&NavigationDeadline.sameDocument(url(),url))return false;
                if((request.isRedirect()||!request.hasGesture())&&navigation.running()){navigation.redirect(url);lastRequested=url;}
                else if(!navigation.running()||!navigation.matches(url))beginNavigation(url);
                return false;
            }
            @Override public boolean shouldOverrideUrlLoading(WebView v,String url){return !allowed(url)||navigation.stopped();}
            @Override public WebResourceResponse shouldInterceptRequest(WebView v,WebResourceRequest request){
                String scheme=request.getUrl().getScheme();
                if("data".equalsIgnoreCase(scheme)||"blob".equalsIgnoreCase(scheme))return null;
                try{RemoteLink.navigation(request.getUrl().toString());return null;}
                catch(IllegalArgumentException e){return new WebResourceResponse("text/plain","UTF-8",403,"Blocked",java.util.Collections.emptyMap(),new java.io.ByteArrayInputStream(new byte[0]));}
            }
            @Override public void onPageStarted(WebView v,String url,android.graphics.Bitmap icon){
                if(closed||!allowed(url))return;
                if(!navigation.running()){if(navigation.stopped()||navigation.matches(url))return;beginNavigation(url);}
                if(!navigation.start(url))return;
                lastRequested=url;title="";if(active&&!address.hasFocus())address.setText(url);notifyUpdated();
            }
            @Override public void onPageFinished(WebView v,String url){
                if(closed||!navigation.finish(url))return;clearDeadline();loading=false;failed=false;progress=100;
                if(active&&allowed(url)&&!address.hasFocus())address.setText(url);if(active&&allowed(url))listener.visited(url);notifyUpdated();
            }
            @Override public void doUpdateVisitedHistory(WebView v,String url,boolean reload){if(!closed&&!navigation.stopped()&&(!navigation.running()||navigation.matches(url))){if(active&&!address.hasFocus()&&allowed(url))address.setText(url);notifyUpdated();}}
            @Override public void onReceivedSslError(WebView v,SslErrorHandler handler,SslError error){handler.cancel();fail(error.getUrl(),"اعتبار HTTPS تأیید نشد. هشدار امنیتی نادیده گرفته نشد.");}
            @Override public void onReceivedError(WebView v,WebResourceRequest request,WebResourceError error){if(request.isForMainFrame())fail(request.getUrl().toString(),"این صفحه باز نشد؛ اینترنت گوشی و نشانی را بررسی و دوباره تلاش کن.");}
            @Override public void onReceivedHttpError(WebView v,WebResourceRequest request,WebResourceResponse response){if(request.isForMainFrame())fail(request.getUrl().toString(),"صفحه پاسخ معتبر نداد (HTTP "+response.getStatusCode()+").");}
            @Override public boolean onRenderProcessGone(WebView v,RenderProcessGoneDetail detail){if(!closed){closed=true;cancelNavigation(true);ViewParent p=v.getParent();if(p instanceof ViewGroup)((ViewGroup)p).removeView(v);v.destroy();listener.crashed(SecureBrowserView.this);}return true;}
        });
        view.setWebChromeClient(new WebChromeClient(){
            @Override public void onProgressChanged(WebView v,int n){if(!closed&&navigation.running()&&!failed){progress=Math.min(99,Math.max(0,n));notifyUpdated();}}
            @Override public void onReceivedTitle(WebView v,String value){if(!closed){title=cleanTitle(value);notifyUpdated();}}
            @Override public void onPermissionRequest(PermissionRequest request){request.deny();}
            @Override public void onGeolocationPermissionsShowPrompt(String origin,GeolocationPermissions.Callback callback){callback.invoke(origin,false,false);}
            @Override public boolean onShowFileChooser(WebView v,ValueCallback<android.net.Uri[]> callback,FileChooserParams params){callback.onReceiveValue(null);return true;}
            @Override public boolean onCreateWindow(WebView v,boolean dialog,boolean gesture,android.os.Message result){
                if(!BrowserAccessPolicy.allowPopup(active,closed,gesture,dialog)||result==null)return false;
                return listener.popup(result);
            }
        });
        view.setDownloadListener((url,userAgent,contentDisposition,mime,length)->{
            if(active&&!closed){
                if(navigation.matches(url)&&navigation.running()){cancelNavigation(false);notifyUpdated();}
                String official=downloadGesture.takeOfficial(url,android.os.SystemClock.uptimeMillis());
                if(official!=null)request(official);
                else request(url);
            }
        });
    }
    private static String cleanTitle(String value){if(value==null)return "";String t=value.replaceAll("[\\p{Cntrl}\\u202a-\\u202e\\u2066-\\u2069]","").trim();return t.length()>80?t.substring(0,80):t;}
    private void clearDeadline(){if(deadlineTask!=null){deadlineHandler.removeCallbacks(deadlineTask);deadlineTask=null;}}
    private void cancelNavigation(boolean stopped){clearDeadline();navigation.cancel(stopped);loading=false;}
    private void beginNavigation(String url){
        clearDeadline();long ticket=navigation.begin(url);lastRequested=url;failed=false;error="";loading=true;progress=0;
        deadlineTask=()->{if(!closed&&navigation.expires(ticket)){deadlineTask=null;failed=true;loading=false;error="پاسخ صفحه در ۴۵ ثانیه نرسید. اینترنت گوشی را بررسی کن و دوباره تلاش کن.";view.stopLoading();notifyUpdated();}};
        deadlineHandler.postDelayed(deadlineTask,NavigationDeadline.TIMEOUT_MS);notifyUpdated();
    }
    private void fail(String url,String detail){if(!closed&&navigation.fail(url)){clearDeadline();failed=true;loading=false;error=detail;notifyUpdated();}}
    private boolean allowed(String url){try{RemoteLink.navigation(url);return true;}catch(IllegalArgumentException e){return false;}}
    private void notifyUpdated(){if(active&&!closed)listener.updated(this);}
    WebView view(){return view;}
    String url(){if(closed)return null;String value=view.getUrl();return allowed(value)?value:null;}
    String title(){return title;} String error(){return error;}
    boolean loading(){return loading;} int progress(){return progress;} boolean desktop(){return desktop;}
    boolean canBack(){return !closed&&view.canGoBack();} boolean canForward(){return !closed&&view.canGoForward();}
    void active(boolean selected){
        if(closed)return;active=selected;
        if(selected){view.onResume();String shown=failed||loading?lastRequested:url();address.setText(shown==null?"":shown);notifyUpdated();}
        else{downloadGesture.clear();view.onPause();clearFind();}
    }
    void pause(){downloadGesture.clear();if(!closed)view.onPause();}
    void resume(){if(!closed&&active)view.onResume();}
    void open(){try{load(RemoteLink.address(address.getText().toString()));}catch(IllegalArgumentException e){listener.message("نشانی معتبر نیست","یک نشانی عمومی HTTPS یا عبارت جست‌وجو وارد کن.",true);}}
    void load(String value){
        String url=RemoteLink.navigation(value);downloadGesture.clear();if(closed)return;
        if(BrowserConnectivity.state(owner)==BrowserAccessPolicy.PhoneNetwork.OFFLINE){cancelNavigation(true);lastRequested=url;failed=true;error="اینترنت گوشی در دسترس نیست. Wi-Fi یا دیتای گوشی را بررسی کن؛ رایانه لازم نیست. نشانک‌ها و تاریخچه همچنان در دسترس‌اند.";if(active)address.setText(url);view.stopLoading();notifyUpdated();return;}
        address.clearFocus();((android.view.inputmethod.InputMethodManager)owner.getSystemService(Context.INPUT_METHOD_SERVICE)).hideSoftInputFromWindow(address.getWindowToken(),0);
        if(!navigation.running()&&!navigation.stopped()&&NavigationDeadline.sameDocument(url(),url)){if(active)address.setText(url);view.loadUrl(url);notifyUpdated();return;}if(navigation.running()){cancelNavigation(true);view.stopLoading();}beginNavigation(url);if(active)address.setText(url);view.loadUrl(url);notifyUpdated();
    }
    void requestCurrent(boolean onStart){
        String raw=address.getText().toString().trim();
        if(raw.isEmpty()&&!onStart)raw=url();
        if(raw==null||raw.isEmpty()){listener.message("لینک دانلود وارد کن","یک لینک مستقیم عمومی را باز یا در کادر بالا وارد کن.",true);return;}request(raw);
    }
    private void request(String value){
        if(RemoteLink.playbackPage(value)){listener.message("این نشانی صفحهٔ پخش است","در خود سایت گزینهٔ دانلود و کیفیت موردنظر را انتخاب کن؛ لینک صفحهٔ پخش، فایل دانلودی نیست.",true);return;}
        try{listener.download(RemoteLink.direct(value));}
        catch(IllegalArgumentException e){listener.message("این لینک قابل واگذاری نیست","اگر لینک دانلود رسمی و عمومی در صفحه دیده می‌شود، روی آن نگه دار تا پنجرهٔ شروع دانلود باز شود. لینک موقت دارای رمز، نشست خصوصی و پخش جریانی به رایانه ارسال نمی‌شوند.",true);}
    }
    boolean back(){if(canBack()){WebBackForwardList list=view.copyBackForwardList();int index=list.getCurrentIndex()-1;String target=index>=0?list.getItemAtIndex(index).getUrl():null;if(allowed(target)&&!(!navigation.running()&&!navigation.stopped()&&NavigationDeadline.sameDocument(url(),target))){if(navigation.running()){cancelNavigation(true);view.stopLoading();}beginNavigation(target);}view.goBack();return true;}return false;}
    void forward(){if(canForward()){WebBackForwardList list=view.copyBackForwardList();int index=list.getCurrentIndex()+1;String target=index<list.getSize()?list.getItemAtIndex(index).getUrl():null;if(allowed(target)&&!(!navigation.running()&&!navigation.stopped()&&NavigationDeadline.sameDocument(url(),target))){if(navigation.running()){cancelNavigation(true);view.stopLoading();}beginNavigation(target);}view.goForward();}}
    void reload(){if(closed)return;if(failed&&lastRequested!=null){load(lastRequested);return;}String target=url();if(target!=null){if(navigation.running()){cancelNavigation(true);view.stopLoading();}beginNavigation(target);view.reload();notifyUpdated();}}
    void reloadOrStop(){if(loading&&!closed){cancelNavigation(true);failed=true;error="بارگذاری متوقف شد. برای ادامه دوباره تلاش کن.";view.stopLoading();notifyUpdated();}else reload();}
    void desktop(boolean enable){
        if(closed||desktop==enable)return;desktop=enable;
        WebSettings settings=view.getSettings();settings.setUserAgentString(enable?WebSettings.getDefaultUserAgent(owner).replace(" Mobile","").replaceAll("Android [^;)]*","Linux x86_64"):null);
        reload();
    }
    void find(String value,WebView.FindListener callback){if(!closed){view.setFindListener(callback);view.findAllAsync(value);}}
    void findNext(boolean forward){if(!closed)view.findNext(forward);}
    void clearFind(){if(!closed){view.setFindListener(null);view.clearMatches();}}
    void close(){downloadGesture.clear();if(closed)return;closed=true;cancelNavigation(true);view.stopLoading();ViewParent parent=view.getParent();if(parent instanceof ViewGroup)((ViewGroup)parent).removeView(view);view.destroy();}
}
