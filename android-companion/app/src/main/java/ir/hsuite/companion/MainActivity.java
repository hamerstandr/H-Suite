package ir.hsuite.companion;
import android.app.*;
import android.content.*;
import android.content.res.ColorStateList;
import android.database.Cursor;
import android.graphics.*;
import android.graphics.drawable.*;
import android.net.Uri;
import android.os.*;
import android.provider.OpenableColumns;
import android.text.Editable;
import android.text.InputFilter;
import android.text.InputType;
import android.text.TextUtils;
import android.text.TextWatcher;
import android.view.*;
import android.view.inputmethod.InputMethodManager;
import android.widget.*;
import java.io.*;
import java.util.ArrayList;
import java.util.concurrent.*;
import org.json.*;

public final class MainActivity extends Activity {
 private LinearLayout panel,body;
 private FrameLayout pendingRoot;
 private ScrollView pendingScroll;
 private TextView status,statusTitle,statusMark,wizardStep,audioState;
 private Button audioToggle;
 private enum Page { DASHBOARD, CONNECTION, MUSIC, MEDIA, DOWNLOADS, FILES, SETTINGS, STATUS, GALLERY, CLIPBOARD, BROWSER }
 private Page page=Page.DASHBOARD;
 private JSONObject connectedInfo;
 private String scanHost;
 private final Handler connectionHandler=new Handler(Looper.getMainLooper());
 private final Runnable checkExpiry=this::checkSessionExpiry;
 private final Runnable checkHealth=this::probeSession;
 private final ExecutorService healthWorker=Executors.newSingleThreadExecutor();
 private boolean probing; private int healthLifecycle;
 private SessionHealth.Result health=SessionHealth.Result.OK;
 private TextView connectionBadge,connectionHero;
 private JSONObject audioInfo;
 private TextView audioTitle;
 private final PlaybackService.Observer playbackObserver=this::renderAudioState;
 private ProgressBar spinner,transferProgress;
 private TextView transferDetails;
 private EditText qr,clip;
 private final ArrayList<View> actions=new ArrayList<>();
 private final ExecutorService worker=Executors.newSingleThreadExecutor();
 private Session session,pendingSession;
 private volatile int epoch;
 private volatile boolean busy;
 private File cached;
 private final DocumentFlow documents=new DocumentFlow();
 private Runnable initialDownloads;
 private SecureBrowserView secureBrowser;
 private final ArrayList<SecureBrowserView> browserTabs=new ArrayList<>();
 private FrameLayout browserWebHost;
 private ScrollView browserLanding;
 private LinearLayout browserStart,browserFindRow;
 private EditText browserAddress,browserFind;
 private TextView browserTitle,browserConnection,browserError,browserFindCount;
 private ImageButton browserPrev,browserNext,browserRefresh,browserTabButton,browserRetry,browserPcButton;
 private FrameLayout browserChromeRoot;
 private LinearLayout browserContent,browserTabsOverview;
 private final java.util.Set<SecureBrowserView> browserHomeTabs=java.util.Collections.newSetFromMap(new java.util.IdentityHashMap<>());
 private final java.util.HashSet<View> browserPcActions=new java.util.HashSet<>();
 private ProgressBar browserProgress;
 private String browserResume;
 private boolean browserShowingStart;

 private ManagedVideoDialog managedVideo;
 private String pendingShare;
 private boolean shareOffered;
 private boolean visible,autoListInFlight,actionDialogOpen;
 private AlertDialog unavailableDownloadDialog;
 private LinearLayout downloadListHost;
 private String lastDownloadSnapshot;
 private EditText downloadSearch;
 private final Runnable autoDownloads=this::refreshDownloadsQuietly;
 private boolean light,helpOpen,compatibility,codeOpen,toolsOpen;
 private int background,surface,raised,ink,muted,accent,onAccent,stroke;
 private static final int UPLOAD=11,SAVE=12,QR_SCAN=13;
 int dp(float n){return Math.round(n*getResources().getDisplayMetrics().density);}

 @Override public void onCreate(Bundle b){
   light=getPreferences(MODE_PRIVATE).getBoolean("light",false);setTheme(light?R.style.HSuiteAppLight:R.style.HSuiteAppDark);super.onCreate(b);
   protectScreen();
   if(Build.VERSION.SDK_INT>=33)setRecentsScreenshotEnabled(false);
   getWindow().setSoftInputMode(WindowManager.LayoutParams.SOFT_INPUT_ADJUST_RESIZE);
   PlaybackService.Request playing=PlaybackService.current();
   if(playing!=null&&!playing.session.isClosed()){
     session=playing.session;
     try{tools(playing.info);}catch(RuntimeException e){reportStartup(e);home();}
   }else home();
   if(b!=null&&session==null)scanHost=b.getString("scanHost");
   if(b!=null&&b.getBoolean("browser",false)){browserResume=BrowserLibrary.origin(b.getString("browserResume"));showBrowser();}consumeShare(getIntent());
   if(session==null&&scanHost==null&&page!=Page.BROWSER)getWindow().getDecorView().post(()->{if(page!=Page.BROWSER&&!busy&&session==null)resumeTrusted();});
   if(Build.VERSION.SDK_INT>=33)getWindow().getDecorView().post(()->{if(isDestroyed()||isFinishing())return;try{getOnBackInvokedDispatcher().registerOnBackInvokedCallback(android.window.OnBackInvokedDispatcher.PRIORITY_DEFAULT,this::navigateBack);}catch(RuntimeException e){reportStartup(e);}});
 }
 @Override protected void onSaveInstanceState(Bundle state){
   super.onSaveInstanceState(state);
   if(scanHost!=null)state.putString("scanHost",scanHost);if(page==Page.BROWSER){state.putBoolean("browser",true);if(browserHistoryEnabled()&&browserResume!=null)state.putString("browserResume",browserResume);}
 }
 @Override public void onConfigurationChanged(android.content.res.Configuration config){
   super.onConfigurationChanged(config);
   if(panel!=null&&page!=Page.BROWSER){
     ViewGroup.LayoutParams params=panel.getLayoutParams();
     params.width=panelWidth(config.screenWidthDp);
     panel.setLayoutParams(params);
   }
   if(browserTabsOverview!=null)renderBrowserTabsOverview();
 }
 @Override protected void onResume(){
   super.onResume();visible=true;
   boolean selectedLight=getPreferences(MODE_PRIVATE).getBoolean("light",false);
   if(selectedLight!=light&&!busy){light=selectedLight;setTheme(light?R.style.HSuiteAppLight:R.style.HSuiteAppDark);if(page==Page.BROWSER&&browserChromeRoot!=null)refreshBrowserTheme();else if(session!=null&&!session.isClosed()&&connectedInfo!=null)showPage(page);else if(session==null||session.isClosed()){String value=qr==null?"":qr.getText().toString();home();if(qr!=null)qr.setText(value);}}
   if(secureBrowser!=null){secureBrowser.resume();renderBrowserTab();}
   checkSessionExpiry();scheduleHealth(0);scheduleDownloads();
   if(page==Page.BROWSER&&browserWebHost!=null)allowBrowserScreenshot();
 }
 @Override protected void onNewIntent(Intent intent){super.onNewIntent(intent);consumeShare(intent);}
 private void consumeShare(Intent intent){
   if(intent==null||!Intent.ACTION_SEND.equals(intent.getAction())||!"text/plain".equals(intent.getType()))return;
   final String text;try{CharSequence value=intent.getCharSequenceExtra(Intent.EXTRA_TEXT);if(value==null)return;text=value.toString();}catch(RuntimeException e){if(!busy||page==Page.BROWSER)state("اشتراک نامعتبر","متن اشتراکی قابل خواندن نیست.",true,false);return;}
   if(!RemoteLink.validSharedText(text)){if(!busy)state("متن قابل پذیرش نیست","فقط یک پیوند یا متن حداکثر ۸۱۹۲ نویسه قابل اشتراک است.",true,false);return;}
   pendingShare=text;shareOffered=false;
   if(!busy){
     if(session==null){if(page!=Page.BROWSER)home();state("اشتراک آماده است","در گوشی منتظر است؛ برای ارسال اختیاری به رایانه بعداً متصل شو. مرور می‌تواند ادامه یابد.",false,false);}
     else offerPendingShare();
   }
 }
 private void offerPendingShare(){
   if(pendingShare==null||shareOffered||busy||session==null||session.isClosed())return;
   final String value=pendingShare,url=RemoteLink.singleSharedUrl(value);
   final boolean download=session.canManageDownloads()&&url!=null,clipboard=session.canClipboard();
   if(!download&&!clipboard){state("اشتراک در انتظار اتصال","برای ارسال لینک، مرکز دانلود را در نشست رایانه فعال کن؛ برای متن، کلیپ‌بورد را فعال کن.",false,false);return;}
   shareOffered=true;
   ArrayList<String> choices=new ArrayList<>();if(download)choices.add("دانلود روی رایانه");if(clipboard)choices.add("ارسال متن به کلیپ‌بورد رایانه");
   dialog().setTitle("اشتراک دریافتی از برنامهٔ دیگر").setItems(choices.toArray(new String[0]),(d,i)->{
     if(download&&i==0)confirmEnqueue(url,true);
     else dialog().setTitle("ارسال متن به رایانه؟").setMessage("فقط متن انتخاب‌شده، با تأیید جداگانه در رایانه ارسال خواهد شد.")
       .setNegativeButton("لغو",null).setPositiveButton("ارسال",(a,w)->sendClipboard(value,true)).show();
   }).setNegativeButton("بعداً",null).setNeutralButton("پاک کردن",(d,w)->{pendingShare=null;shareOffered=false;if(page!=Page.BROWSER)showPage(page);}).show();
 }
 private void pendingCard(LinearLayout target){
   if(pendingShare==null)return;
   LinearLayout c=card(target,raised);text(c,"اشتراک در انتظار ارسال",15,ink,true);text(c,"اطلاعات هنوز به رایانه فرستاده نشده است.",13,muted,false);
   if(session!=null)iconButton(c,"بررسی و ارسال","send",true,()->{shareOffered=false;offerPendingShare();});
   iconButton(c,"پاک کردن اشتراک","clear",false,()->{pendingShare=null;shareOffered=false;if(session==null)home();else showPage(page);});
 }
 @Override protected void onPause(){protectScreen();if(secureBrowser!=null)secureBrowser.pause();visible=false;healthLifecycle++;connectionHandler.removeCallbacks(autoDownloads);connectionHandler.removeCallbacks(checkHealth);super.onPause();}
 @Override protected void onStop(){if(managedVideo!=null){managedVideo.close();managedVideo=null;}super.onStop();}
 private int panelWidth(int widthDp){return widthDp>720?dp(660):-1;}
 private void checkSessionExpiry(){
   connectionHandler.removeCallbacks(checkExpiry);
   if(session==null)return;
   long remaining=session.remainingAudioMillis();
   if(session.isClosed()||remaining<=0){
     if(BrowserAccessPolicy.preserveBrowserOnDisconnect(page==Page.BROWSER)){browserPcLost("نشست رایانه پایان یافته؛ اینترنت و نشانک‌های گوشی همچنان مستقل‌اند.");return;}
     home();
     if(visible&&savedPc()!=null){final int id=epoch;connectionHandler.postDelayed(()->{if(visible&&id==epoch&&page!=Page.BROWSER)resumeTrusted();},3000);}
     else state("نشست پایان یافت","برای ادامه، نشست تازه‌ای در رایانه آغاز کن.",true,false);
   }else connectionHandler.postDelayed(checkExpiry,remaining);
 }
 private void scheduleHealth(long delay){
   connectionHandler.removeCallbacks(checkHealth);
   if(visible&&session!=null&&!session.isClosed())connectionHandler.postDelayed(checkHealth,delay);
 }
 private void probeSession(){
   if(!visible||session==null||session.isClosed())return;
   if(probing){scheduleHealth(2000);return;}
   final Session current=session;final int requestEpoch=epoch,requestLifecycle=healthLifecycle;probing=true;
   healthWorker.execute(()->{
     SessionHealth.Result result=current.probe();
     ui(()->{
       probing=false;
       if(!visible||session!=current||epoch!=requestEpoch||healthLifecycle!=requestLifecycle){scheduleHealth(0);return;}
       if(result==SessionHealth.Result.ENDED||result==SessionHealth.Result.SECURITY){
         String message=result==SessionHealth.Result.SECURITY?"هویت رایانه تأیید نشد؛ در رایانه یک نشست امن تازه بساز.":"نشست رایانه پایان یافته؛ برای اتصال موقت تازه در رایانه جفت‌سازی را باز کن.";
         if(page==Page.BROWSER){browserPcLost(message);return;}
         home();state("اتصال پایان یافت",message,true,false);return;
       }
       boolean changed=health!=result;health=result;syncConnectionHeader();
       if(!busy&&(changed||result==SessionHealth.Result.UNREACHABLE)){
         if(result==SessionHealth.Result.UNREACHABLE)state("ارتباط موقتاً قطع است","در حال تلاش برای بازیابی همین نشست امن؛ برای نشست تازه از صفحهٔ اتصال استفاده کن.",true,false);
         else state("متصل","ارتباط امن با رایانه دوباره برقرار شد.",false,false);
       }
       if(page==Page.BROWSER)renderBrowserTab();
       scheduleHealth(10000);
     });
   });
 }
 private void syncConnectionHeader(){
   if(page==Page.BROWSER||session==null)return;
   boolean live=SessionHealth.connected(health);
   if(connectionBadge!=null){connectionBadge.setText(live?"● متصل":"● قطع موقت");connectionBadge.setTextColor(live?accent:theme.error);}
   if(connectionHero!=null)connectionHero.setText(live?("رایانهٔ متصل: "+session.pairing.ip+"  •  ارتباط رمزنگاری‌شده"):("نشست موقت: "+session.pairing.ip+"  •  در انتظار بازیابی ارتباط"));
 }
 private VisualTheme theme;
 private void palette(){
   theme=VisualTheme.of(light);
   background=theme.background;surface=theme.surface;raised=theme.raised;
   ink=theme.ink;muted=theme.muted;accent=theme.accent;onAccent=theme.onAccent;stroke=theme.stroke;
 }
 private GradientDrawable rounded(int fill,float radius,int border){GradientDrawable d=new GradientDrawable();d.setColor(fill);d.setCornerRadius(dp(radius));if(border!=0)d.setStroke(dp(1),border);return d;}
 private GradientDrawable glass(int fill,float radius,int border){
   int top=blend(fill,light?0xffffffff:0xff658ead,light?.18f:.13f);
   int bottom=blend(fill,background,light?.05f:.13f);
   // Primary actions use an opaque, contrast-safe fill. The illumination stays on surfaces.
   if(fill==accent){top=fill;bottom=fill;}
   GradientDrawable d=new GradientDrawable(GradientDrawable.Orientation.TL_BR,new int[]{top,fill,bottom});
   d.setCornerRadius(dp(radius));if(border!=0)d.setStroke(dp(1),border);return d;
 }
 private android.graphics.drawable.Drawable focusSurface(int fill,int radius,boolean primary){
   android.graphics.drawable.StateListDrawable states=new android.graphics.drawable.StateListDrawable();
   states.addState(new int[]{-android.R.attr.state_enabled},rounded(theme.disabledFill,radius,stroke));
   int ring=primary?onAccent:theme.focus;GradientDrawable focused=glass(fill,radius,ring);focused.setStroke(dp(2),ring);
   states.addState(new int[]{android.R.attr.state_focused},focused);
   states.addState(new int[]{},glass(fill,radius,stroke));
   return new RippleDrawable(ColorStateList.valueOf(primary?(light?0x26000000:0x2b163d46):(light?0x16086d68:0x2284e5d9)),states,null);
 }
 private android.graphics.drawable.Drawable focusField(){
   android.graphics.drawable.StateListDrawable states=new android.graphics.drawable.StateListDrawable();
   GradientDrawable focused=rounded(background,14,theme.focus);focused.setStroke(dp(2),theme.focus);
   states.addState(new int[]{android.R.attr.state_focused},focused);
   states.addState(new int[]{},rounded(background,14,stroke));return states;
 }
 private void styleSwitch(android.widget.Switch control){
   control.setTextColor(ink);control.setMinHeight(dp(48));control.setTextSize(14);control.setSwitchPadding(dp(10));
   int[][] states={new int[]{-android.R.attr.state_enabled},new int[]{android.R.attr.state_checked},new int[]{}};
   control.setThumbTintList(new ColorStateList(states,new int[]{theme.disabledInk,onAccent,muted}));
   control.setTrackTintList(new ColorStateList(states,new int[]{theme.disabledFill,accent,stroke}));
 }
 private boolean stackActions(){android.content.res.Configuration cfg=getResources().getConfiguration();return VisualTheme.stackButtons(cfg.screenWidthDp,cfg.fontScale);}
 private static int blend(int a,int b,float f){
   return Color.rgb((int)(Color.red(a)*(1-f)+Color.red(b)*f),(int)(Color.green(a)*(1-f)+Color.green(b)*f),(int)(Color.blue(a)*(1-f)+Color.blue(b)*f));
 }
 private LinearLayout vertical(){LinearLayout l=new LinearLayout(this);l.setOrientation(LinearLayout.VERTICAL);return l;}
 private LinearLayout row(){LinearLayout l=new LinearLayout(this);l.setOrientation(LinearLayout.HORIZONTAL);l.setGravity(Gravity.CENTER_VERTICAL);return l;}
 private void gap(LinearLayout l,int n){View v=new View(this);l.addView(v,new LinearLayout.LayoutParams(-1,dp(n)));}
 private TextView label(String t,int size,int color,boolean bold){TextView v=new TextView(this);v.setText(t);v.setTextSize(size);v.setTextColor(color);v.setLineSpacing(dp(2),1.10f);if(android.os.Build.VERSION.SDK_INT>=29)v.setBreakStrategy(android.graphics.text.LineBreaker.BREAK_STRATEGY_SIMPLE);if(bold)v.setTypeface(getResources().getFont(R.font.vazirmatn),Typeface.BOLD);return v;}
 private TextView text(LinearLayout host,String t,int size,int color,boolean bold){TextView v=label(t,size,color,bold);host.addView(v,new LinearLayout.LayoutParams(-1,-2));return v;}
 private LinearLayout card(LinearLayout host,int fill){LinearLayout l=vertical();if(compatibility)l.setBackgroundColor(fill);else l.setBackground(glass(fill,20,stroke));l.setPadding(dp(12),dp(12),dp(12),dp(12));LinearLayout.LayoutParams p=new LinearLayout.LayoutParams(-1,-2);p.setMargins(0,0,0,dp(9));host.addView(l,p);return l;}
 private TextView chip(LinearLayout host,String s){TextView v=label(s,12,accent,true);v.setGravity(Gravity.CENTER);v.setPadding(dp(10),dp(7),dp(10),dp(7));if(compatibility)v.setBackgroundColor(raised);else v.setBackground(rounded(raised,16,stroke));host.addView(v,new LinearLayout.LayoutParams(-2,-2));return v;}
 private void layout(boolean homeScreen,String toolTitle,String hostIp){
   palette();connectionBadge=null;connectionHero=null;actions.clear();dashboardGridRow=null;dashboardGridCount=0;transferProgress=null;transferDetails=null;FrameLayout root=new FrameLayout(this);
   if(compatibility)root.setBackgroundColor(background);else root.setBackground(new GradientDrawable(GradientDrawable.Orientation.TL_BR,new int[]{light?0xffdceef1:0xff173c50,background,light?0xffe5e3f8:0xff202947}));
   ScrollView sc=new ScrollView(this);sc.setFillViewport(true);sc.setClipToPadding(false);sc.setVerticalScrollBarEnabled(false);root.addView(sc,new FrameLayout.LayoutParams(-1,-1));
   pendingRoot=root;pendingScroll=sc;
   LinearLayout outer=vertical();outer.setGravity(Gravity.CENTER_HORIZONTAL);outer.setPadding(dp(12),dp(10),dp(12),dp(24));sc.addView(outer,new ScrollView.LayoutParams(-1,-2));
   panel=vertical();panel.setLayoutDirection(View.LAYOUT_DIRECTION_RTL);int wide=getResources().getConfiguration().screenWidthDp;outer.addView(panel,new LinearLayout.LayoutParams(panelWidth(wide),-2));
   LinearLayout toolbar=row();panel.addView(toolbar,new LinearLayout.LayoutParams(-1,-2));
   if(!compatibility){ImageView logo=new ImageView(this);logo.setImportantForAccessibility(View.IMPORTANT_FOR_ACCESSIBILITY_NO);logo.setImageResource(R.drawable.hsuite_icon);toolbar.addView(logo,new LinearLayout.LayoutParams(dp(44),dp(44)));}
   LinearLayout brand=vertical();LinearLayout.LayoutParams bp=new LinearLayout.LayoutParams(0,-2,1);bp.setMarginStart(dp(11));toolbar.addView(brand,bp);
   TextView brandName=text(brand,"H Suite",20,ink,true);brandName.setGravity(Gravity.START);brandName.setTextDirection(View.TEXT_DIRECTION_LTR);text(brand,"همراه رایانه",12,muted,false);
   if(!homeScreen)connectionBadge=chip(toolbar,"● متصل");
   ImageButton settingsButton=browserIconButton("تنظیمات برنامه","tools",false);toolbar.addView(settingsButton,new LinearLayout.LayoutParams(dp(BrowserToolbar.TARGET_DP),dp(BrowserToolbar.TARGET_DP)));settingsButton.setOnClickListener(v->{if(!busy)showLocalSettings();});
   gap(panel,12);
   LinearLayout hero=card(panel,surface);
   LinearLayout heroRow=row();hero.addView(heroRow,new LinearLayout.LayoutParams(-1,-2));
   if(!compatibility){ImageView heroGlyph=new ImageView(this);heroGlyph.setImageDrawable(new SuiteIcon(homeScreen?"desktop":"lock",accent));heroGlyph.setPadding(dp(12),dp(12),dp(12),dp(12));heroGlyph.setBackground(rounded(raised,16,stroke));heroRow.addView(heroGlyph,new LinearLayout.LayoutParams(dp(54),dp(54)));heroGlyph.setImportantForAccessibility(View.IMPORTANT_FOR_ACCESSIBILITY_NO);}
   LinearLayout heroText=vertical();LinearLayout.LayoutParams heroLp=new LinearLayout.LayoutParams(0,-2,1);heroLp.setMarginStart(dp(11));heroRow.addView(heroText,heroLp);
   wizardStep=text(heroText,homeScreen?"گام ۱ از ۳  •  یافتن دستگاه":"نشست خصوصی",12,accent,true);
   gap(heroText,4);
   text(heroText,homeScreen?"با رایانه‌ات ارتباط بگیر":toolTitle,22,ink,true);
   gap(heroText,4);
   connectionHero=text(heroText,homeScreen?"برای اتصال، فقط یکی از راه‌های زیر را انتخاب کن.":("رایانهٔ متصل: "+hostIp+"  •  ارتباط رمزنگاری‌شده"),13,muted,false);if(!homeScreen)syncConnectionHeader();
   LinearLayout statusCard=card(panel,raised),statusRow=row();statusCard.addView(statusRow,new LinearLayout.LayoutParams(-1,-2));statusMark=label("●",20,accent,true);statusMark.setGravity(Gravity.CENTER);if(!compatibility)statusMark.setBackground(rounded(background,12,stroke));LinearLayout.LayoutParams markLp=new LinearLayout.LayoutParams(dp(36),dp(36));markLp.setMarginEnd(dp(10));statusRow.addView(statusMark,markLp);
   LinearLayout sl=vertical();statusRow.addView(sl,new LinearLayout.LayoutParams(0,-2,1));statusTitle=text(sl,"آمادهٔ اتصال",16,ink,true);status=text(sl,"",13,muted,false);status.setAccessibilityLiveRegion(View.ACCESSIBILITY_LIVE_REGION_POLITE);
   spinner=new ProgressBar(this);spinner.setIndeterminateTintList(ColorStateList.valueOf(accent));spinner.setVisibility(View.GONE);statusRow.addView(spinner,new LinearLayout.LayoutParams(dp(24),dp(24)));
   body=vertical();panel.addView(body,new LinearLayout.LayoutParams(-1,-2));
 }
 private static void reportStartup(RuntimeException e){
   StackTraceElement[] frames=e.getStackTrace();
   android.util.Log.e("HSuiteStartup",e.getClass().getName()+(frames.length==0?"":" at "+frames[0].getClassName()+":"+frames[0].getLineNumber()));
 }
 // Mount only a complete view tree. On target 36, the system enforces edge-to-edge.
 // Apply bar styling after attachment, using the root controller rather than a pre-decor Window controller.
 private void mount(){
   final FrameLayout root=pendingRoot;final ScrollView sc=pendingScroll;
   if(root==null||sc==null)throw new IllegalStateException("Root unavailable");
   if(Build.VERSION.SDK_INT>=30){
      root.setOnApplyWindowInsetsListener((v,insets)->{
        android.graphics.Insets a=insets.getInsets(WindowInsets.Type.systemBars()|WindowInsets.Type.displayCutout());
        android.graphics.Insets ime=insets.getInsets(WindowInsets.Type.ime());
        sc.setPadding(a.left,a.top,a.right,Math.max(a.bottom,ime.bottom));return insets;
      });
   }else root.setFitsSystemWindows(true);
   setContentView(root);
   root.post(()->{
     if(!root.isAttachedToWindow()||isDestroyed()||isFinishing())return;
     try{
       if(Build.VERSION.SDK_INT>=30){
         if(Build.VERSION.SDK_INT<35)getWindow().setDecorFitsSystemWindows(false);
         WindowInsetsController c=root.getWindowInsetsController();
         if(c!=null){int flags=WindowInsetsController.APPEARANCE_LIGHT_STATUS_BARS|WindowInsetsController.APPEARANCE_LIGHT_NAVIGATION_BARS;c.setSystemBarsAppearance(light?flags:0,flags);}
       }else{
         getWindow().setStatusBarColor(background);getWindow().setNavigationBarColor(background);
         getWindow().getDecorView().setSystemUiVisibility(light?View.SYSTEM_UI_FLAG_LIGHT_STATUS_BAR|View.SYSTEM_UI_FLAG_LIGHT_NAVIGATION_BAR:0);
       }
       root.requestApplyInsets();
     }catch(RuntimeException e){reportStartup(e);}
   });
 }
 private Button compact(String label,boolean primary){Button b=new Button(this);b.setText(label);b.setAllCaps(false);b.setTextSize(14);b.setSingleLine(false);b.setGravity(Gravity.CENTER);b.setTextColor(new ColorStateList(new int[][]{new int[]{-android.R.attr.state_enabled},new int[]{}},new int[]{theme.disabledInk,primary?onAccent:ink}));b.setTypeface(getResources().getFont(R.font.vazirmatn),Typeface.BOLD);if(compatibility)b.setBackgroundTintList(ColorStateList.valueOf(primary?accent:raised));else b.setBackground(focusSurface(primary?accent:raised,15,primary));b.setPadding(dp(10),dp(8),dp(10),dp(8));b.setMinHeight(dp(48));b.setMinimumHeight(dp(48));b.setMinWidth(dp(48));return b;}
 private Button button(LinearLayout host,String s,boolean primary,Runnable action){Button b=compact(s,primary);LinearLayout.LayoutParams p=new LinearLayout.LayoutParams(-1,-2);p.setMargins(0,dp(7),0,0);host.addView(b,p);actions.add(b);b.setOnClickListener(v->{if(!busy||page==Page.BROWSER&&!browserPcActions.contains(b))action.run();});return b;}
 private void icon(Button b,String kind,boolean primary){
   SuiteIcon icon=new SuiteIcon(kind,primary?onAccent:ink);icon.setBounds(0,0,dp(20),dp(20));
   b.setCompoundDrawablesRelative(icon,null,null,null);b.setCompoundDrawablePadding(dp(7));
 }
 private Button iconButton(LinearLayout host,String label,String kind,boolean primary,Runnable action){
   Button b=button(host,label,primary,action);icon(b,kind,primary);return b;
 }
 private Button audioButton(LinearLayout host,String label,String kind,boolean primary,Runnable action){
   // Playback must stay available while the independent worker downloads or uploads.
   Button b=iconButton(host,label,kind,primary,action);
   actions.remove(b);b.setOnClickListener(v->action.run());return b;
 }
 private void iconPair(LinearLayout host,String a,String ai,Runnable aa,String b,String bi,Runnable ba){
   if(stackActions()){iconButton(host,a,ai,false,aa);iconButton(host,b,bi,false,ba);return;}
   LinearLayout row=row();host.addView(row,new LinearLayout.LayoutParams(-1,-2));
   Button first=compact(a,false),second=compact(b,false);icon(first,ai,false);icon(second,bi,false);
   LinearLayout.LayoutParams p=new LinearLayout.LayoutParams(0,-2,1);p.setMarginEnd(dp(6));
   row.addView(first,p);row.addView(second,new LinearLayout.LayoutParams(0,-2,1));
   actions.add(first);actions.add(second);first.setOnClickListener(v->{if(!busy||page==Page.BROWSER)aa.run();});second.setOnClickListener(v->{if(!busy||page==Page.BROWSER)ba.run();});
 }
 private void pairButtons(LinearLayout host,String l1,Runnable a1,String l2,Runnable a2){if(stackActions()){button(host,l1,false,a1);button(host,l2,false,a2);return;}LinearLayout r=row();host.addView(r,new LinearLayout.LayoutParams(-1,-2));Button b1=compact(l1,false),b2=compact(l2,false);LinearLayout.LayoutParams p=new LinearLayout.LayoutParams(0,-2,1);p.setMarginEnd(dp(6));r.addView(b1,p);r.addView(b2,new LinearLayout.LayoutParams(0,-2,1));actions.add(b1);actions.add(b2);b1.setOnClickListener(v->{if(!busy)a1.run();});b2.setOnClickListener(v->{if(!busy)a2.run();});}
 private EditText input(LinearLayout host,String hint,int lines,boolean pairing){EditText e=new EditText(this);e.setHint(hint);e.setTextColor(ink);e.setHintTextColor(muted);e.setTextSize(15);e.setMinLines(lines);e.setMinHeight(dp(48));e.setMaxLines(pairing?4:8);e.setGravity(Gravity.TOP|Gravity.START);if(!compatibility)e.setBackground(focusField());e.setPadding(dp(13),dp(13),dp(13),dp(13));e.setSaveEnabled(false);e.setImportantForAutofill(View.IMPORTANT_FOR_AUTOFILL_NO);
   e.setInputType(InputType.TYPE_CLASS_TEXT|InputType.TYPE_TEXT_FLAG_MULTI_LINE|InputType.TYPE_TEXT_FLAG_NO_SUGGESTIONS);
   if(pairing){e.setTextDirection(View.TEXT_DIRECTION_LTR);e.setLayoutDirection(View.LAYOUT_DIRECTION_LTR);e.setFilters(new InputFilter[]{new InputFilter.LengthFilter(256)});}host.addView(e,new LinearLayout.LayoutParams(-1,-2));return e;}
 private void state(String title,String message,boolean error,boolean running){statusTitle.setText(title);status.setText(message);statusMark.setText(error?"!":running?"◌":"●");statusMark.setTextColor(error?theme.error:accent);spinner.setVisibility(running?View.VISIBLE:View.GONE);}
 private void setBusy(boolean value){busy=value;for(View v:actions){boolean enabled=BrowserAccessPolicy.toolbarEnabled(page==Page.BROWSER,browserPcActions.contains(v),value);v.setEnabled(enabled);v.setAlpha(1f);if(v instanceof ImageButton b)b.setImageAlpha(enabled?255:110);}if(page==Page.BROWSER)renderBrowserTab();}
 // PC pairing, file/clipboard and other control surfaces stay protected. Both normal
 // browser entry points use the same render boundary; never clear a flag on a stale PC view.
 private void protectScreen(){getWindow().addFlags(WindowManager.LayoutParams.FLAG_SECURE);}
 private void allowBrowserScreenshot(){
   if(ScreenshotPolicy.browserAllowed(page==Page.BROWSER,visible,browserWebHost!=null))getWindow().clearFlags(WindowManager.LayoutParams.FLAG_SECURE);
 }
 private AlertDialog.Builder dialog(){
   // Dialog windows are independent from the browser activity; protect private history,
   // pending shares and PC confirmations without disabling capture of the normal page.
   return new AlertDialog.Builder(this,light?R.style.HSuiteDialogLight:R.style.HSuiteDialogDark){
     @Override public AlertDialog create(){AlertDialog d=super.create();if(d.getWindow()!=null)d.getWindow().addFlags(WindowManager.LayoutParams.FLAG_SECURE);return d;}
   };
 }
 private void showLocalSettings(){
   String appearance=light?"ظاهر برنامه • روشن":"ظاهر برنامه • تیره";
   dialog().setTitle("تنظیمات H Suite").setItems(new String[]{appearance,"حمایت از توسعه"},(d,index)->{
     if(index==0)dialog().setTitle("ظاهر برنامه").setSingleChoiceItems(new String[]{"تم روشن","تم تیره"},light?0:1,(choice,which)->{choice.dismiss();applyAppearance(which==0);}).setNegativeButton("لغو",null).show();
     else showDeveloperSupport();
   }).setNegativeButton("بستن",null).show();
 }
 private void applyAppearance(boolean selectedLight){
   if(light==selectedLight)return;
   light=selectedLight;getPreferences(MODE_PRIVATE).edit().putBoolean("light",light).apply();
   setTheme(light?R.style.HSuiteAppLight:R.style.HSuiteAppDark);CalendarWidget.updateAll(this);
   if(page==Page.BROWSER&&browserChromeRoot!=null)refreshBrowserTheme();
   else if(session!=null&&!session.isClosed()&&connectedInfo!=null)showPage(page);
   else if(session==null||session.isClosed()){String value=qr==null?"":qr.getText().toString();home();if(qr!=null)qr.setText(value);}
 }
 private void showDeveloperSupport(){
   LinearLayout info=vertical();info.setPadding(dp(20),dp(8),dp(20),dp(8));text(info,"حمایت مالی کاملاً اختیاری است و روی هیچ قابلیتی اثر ندارد.",14,ink,false);
   text(info,"حامد مومن • بانک بلو",16,ink,true);
   TextView card=label("6219 8619 0537 0614",19,ink,true);card.setTextDirection(View.TEXT_DIRECTION_LTR);card.setGravity(Gravity.CENTER);card.setContentDescription("شماره کارت حمایت از توسعه");info.addView(card,new LinearLayout.LayoutParams(-1,-2));
   dialog().setTitle("حمایت از توسعه").setView(info).setNegativeButton("بستن",null).setPositiveButton("کپی شماره کارت",(d,w)->{
     android.content.ClipboardManager clipboard=(android.content.ClipboardManager)getSystemService(CLIPBOARD_SERVICE);
     if(clipboard==null)return;ClipData data=ClipData.newPlainText("شماره کارت حمایت","6219861905370614");
     if(Build.VERSION.SDK_INT>=33){PersistableBundle extras=new PersistableBundle();extras.putBoolean(ClipDescription.EXTRA_IS_SENSITIVE,true);data.getDescription().setExtras(extras);}
     clipboard.setPrimaryClip(data);Toast.makeText(this,"شماره کارت کپی شد",Toast.LENGTH_SHORT).show();
   }).show();
 }
 private void home(){
   if(compatibility){buildHome();return;}
   UiRecovery.render(this::buildHome,()->{compatibility=true;buildHome();},MainActivity::reportStartup);
 }
 private void buildHome(){
   connectionStep=false;protectScreen();
   disposeBrowser();clearDownloadPage();connectedInfo=null;page=Page.DASHBOARD;scanHost=null;shareOffered=false;
   epoch++;documents.reset();initialDownloads=null;closeSessions();busy=false;discard();layout(true,"","");state(compatibility?"حالت سازگاری":"آمادهٔ اتصال",compatibility?"رابط ساده فعال شد. اتصال امن و جستجو در دسترس است.":"هر دو دستگاه باید در یک شبکهٔ مطمئن باشند.",false,false);
   LinearLayout freeBrowser=card(body,surface);
   text(freeBrowser,"مرورگر مستقل",18,ink,true);text(freeBrowser,"با اینترنت یا دیتای گوشی مرور کن. حتی بدون رایانه، نشانک‌ها و تاریخچه در دسترس‌اند.",13,muted,false);
   Button openWeb=compact("باز کردن مرورگر • بدون رایانه",true);icon(openWeb,"browser",true);openWeb.setContentDescription("باز کردن مرورگر مستقل بدون نیاز به اتصال رایانه");freeBrowser.addView(openWeb,new LinearLayout.LayoutParams(-1,-2));openWeb.setOnClickListener(v->openIndependentBrowser());
   Button openCalendar=compact("تقویم و اوقات شرعی (آفلاین)",false);icon(openCalendar,"calendar",false);freeBrowser.addView(openCalendar,new LinearLayout.LayoutParams(-1,-2));openCalendar.setOnClickListener(v->startActivity(new Intent(this,CalendarActivity.class)));
   pendingCard(body);
   LinearLayout c=card(body,surface);
   text(c,"روش اتصال",16,ink,true);
   text(c,"در H Center جفت‌سازی امن اندروید را روشن کن.",13,muted,false);
   iconButton(c,"یافتن رایانه‌های نزدیک","wifi",true,this::discover);
   android.widget.Switch rememberDevice=new android.widget.Switch(this);
   rememberDevice.setText("اجازهٔ ثبت این گوشی به‌عنوان دستگاه مورد اعتماد");
   styleSwitch(rememberDevice);
   rememberDevice.setMinHeight(dp(48));
   rememberDevice.setChecked(getPreferences(MODE_PRIVATE).getBoolean("shareDeviceIdentity",false));
   rememberDevice.setOnCheckedChangeListener((button,enabled)->
       getPreferences(MODE_PRIVATE).edit().putBoolean("shareDeviceIdentity",enabled).apply());
   c.addView(rememberDevice,new LinearLayout.LayoutParams(-1,-2));
   actions.add(rememberDevice);
   if(savedPc()!=null){
     iconButton(c,"اتصال به رایانهٔ مورد اعتماد","lock",true,this::resumeTrusted);
     iconButton(c,"فراموش کردن رایانه","clear",false,()->{
       LinearLayout review=connectionPage("لغو اعتماد روی گوشی","اتصال ذخیره‌شده از گوشی پاک می‌شود. برای لغو اعتماد در رایانه هم گوشی را در H Center حذف کن.");
       button(review,"فراموش کن",true,()->{getPreferences(MODE_PRIVATE).edit().remove("trustedIp").remove("trustedKeyPin").apply();home();});
     });
   }

   LinearLayout extra=vertical();c.addView(extra,new LinearLayout.LayoutParams(-1,-2));
   Button show=button(extra,codeOpen?"بستن گزینه‌های پیشرفته ▲":"گزینه‌های پیشرفتهٔ اتصال ▼",false,()->{});
   LinearLayout form=vertical();extra.addView(form,new LinearLayout.LayoutParams(-1,-2));form.setVisibility(codeOpen?View.VISIBLE:View.GONE);
   iconButton(form,"اسکن کد QR","qr",false,()->scan(null));
   iconButton(form,"ورود دستی IP و پورت","desktop",false,this::manualPair);
   qr=input(form,"HSUITE1 | کد جفت‌سازی",3,true);
   iconButton(form,"چسباندن از کلیپ‌بورد","clipboard",false,()->{
     ClipboardManager clipboard=(ClipboardManager)getSystemService(CLIPBOARD_SERVICE);
     ClipData d=clipboard.getPrimaryClip();
     if(d==null||d.getItemCount()==0||d.getItemAt(0).getText()==null){state("کدی پیدا نشد","متن QR رایانه را کپی کن.",true,false);return;}
     qr.setText(d.getItemAt(0).getText());state("کد آماده است","برای تأیید رایانه، ادامه را بزن.",false,false);
   });
   iconButton(form,"ادامه و بررسی کد","lock",true,this::startPair);
   show.setOnClickListener(v->{if(busy)return;codeOpen=!codeOpen;form.setVisibility(codeOpen?View.VISIBLE:View.GONE);show.setText(codeOpen?"بستن گزینه‌های پیشرفته ▲":"گزینه‌های پیشرفتهٔ اتصال ▼");if(!codeOpen)qr.setText("");});
   LinearLayout guide=card(body,raised);
   Button guideBtn=button(guide,helpOpen?"بستن راهنمای اتصال ▲":"راهنمای اتصال ▼",false,()->{});
   LinearLayout instructions=vertical();guide.addView(instructions,new LinearLayout.LayoutParams(-1,-2));
   text(instructions,"۱. گوشی و رایانه روی یک Wi-Fi مورد اعتماد باشند.",13,muted,false);gap(instructions,5);
   text(instructions,"۲. در H Center ابزار دلخواه و جفت‌سازی امن را باز کن. سپس در گوشی رایانهٔ نزدیک را انتخاب کن.",13,muted,false);gap(instructions,5);
   text(instructions,"۳. فقط اگر نشان روی گوشی و رایانه یکی است، اتصال را در رایانه تأیید کن. اتصال فقط برای همین نشست است.",13,muted,false);
   instructions.setVisibility(helpOpen?View.VISIBLE:View.GONE);
   guideBtn.setOnClickListener(v->{if(busy)return;helpOpen=!helpOpen;instructions.setVisibility(helpOpen?View.VISIBLE:View.GONE);guideBtn.setText(helpOpen?"بستن راهنمای اتصال ▲":"راهنمای اتصال ▼");});
   LinearLayout tools=card(body,surface);
   Button reveal=button(tools,toolsOpen?"بستن ابزارها ▲":"ابزارها و جست‌وجو ▼",false,()->{});icon(reveal,"search",false);
   LinearLayout toolContent=vertical();tools.addView(toolContent,new LinearLayout.LayoutParams(-1,-2));toolContent.setVisibility(toolsOpen?View.VISIBLE:View.GONE);
   text(toolContent,"ابزارهای فعال را از رایانه انتخاب کن.",13,muted,false);
   String[] names={"داشبورد رایانه","انتقال فایل","گالری عکس","کلیپ‌بورد","کنترل موسیقی و دانلود"};
   String[] desc={"مشاهدهٔ وضعیت ارتباط","ارسال و دریافت فایل","نمایش تصویر انتخاب‌شده","ارسال و دریافت متن","پخش و کنترل از گوشی"};
   String[] marks={"desktop","file","gallery","clipboard","music"};
   ArrayList<View> result=new ArrayList<>();ArrayList<String> keys=new ArrayList<>();
   LinearLayout list=vertical();search(toolContent,"جست‌وجو در ابزارها",result,keys);
   toolContent.addView(list,new LinearLayout.LayoutParams(-1,-2));
   for(int i=0;i<names.length;i++){String tool=names[i];View entry=modulePreview(list,marks[i],tool,desc[i]);entry.setMinimumHeight(dp(52));entry.setFocusable(true);if(!compatibility)entry.setBackground(new RippleDrawable(ColorStateList.valueOf(0x3383e5d3),rounded(Color.TRANSPARENT,12,0),null));entry.setContentDescription(tool+"، راهنمای اتصال");entry.setOnClickListener(v->{if(!busy)dialog().setTitle(tool).setMessage("در H Center همین ابزار را باز کن و «جفت‌سازی امن اندروید» را بزن. سپس یکی از روش‌های اتصال را انتخاب کن.").setPositiveButton("متوجه شدم",null).show();});result.add(entry);keys.add(tool+" "+desc[i]);}
   reveal.setOnClickListener(v->{if(busy)return;toolsOpen=!toolsOpen;reveal.setText(toolsOpen?"بستن ابزارها ▲":"ابزارها و جست‌وجو ▼");toolContent.setVisibility(toolsOpen?View.VISIBLE:View.GONE);});
   text(body,"اتصال بدون اینترنت؛ دسترسی فقط با تأیید دو دستگاه.",12,muted,false);mount();
 }
 private View modulePreview(LinearLayout host,String mark,String title,String description){
   LinearLayout r=row();r.setPadding(0,dp(5),0,dp(5));host.addView(r,new LinearLayout.LayoutParams(-1,-2));
   ImageView iv=new ImageView(this);iv.setImportantForAccessibility(View.IMPORTANT_FOR_ACCESSIBILITY_NO);iv.setImageDrawable(new SuiteIcon(mark,accent));iv.setPadding(dp(9),dp(9),dp(9),dp(9));iv.setBackground(rounded(raised,12,stroke));r.addView(iv,new LinearLayout.LayoutParams(dp(42),dp(42)));
   LinearLayout t=vertical();LinearLayout.LayoutParams p=new LinearLayout.LayoutParams(0,-2,1);p.setMarginStart(dp(10));r.addView(t,p);text(t,title,14,ink,true);text(t,description,12,muted,false);return r;
 }
 private EditText search(LinearLayout host,String hint,ArrayList<View> rows,ArrayList<String> keys){LinearLayout r=row();host.addView(r,new LinearLayout.LayoutParams(-1,-2));EditText field=new EditText(this);field.setSingleLine(true);field.setHint(hint);field.setTextColor(ink);field.setHintTextColor(muted);field.setTextSize(14);field.setMinHeight(dp(48));field.setPadding(dp(12),0,dp(12),0);if(!compatibility)field.setBackground(focusField());field.setSaveEnabled(false);field.setImportantForAutofill(View.IMPORTANT_FOR_AUTOFILL_NO);field.setInputType(InputType.TYPE_CLASS_TEXT|InputType.TYPE_TEXT_FLAG_NO_SUGGESTIONS);r.addView(field,new LinearLayout.LayoutParams(0,-2,1));Button clear=compact("پاک",false);LinearLayout.LayoutParams p=new LinearLayout.LayoutParams(-2,-2);p.setMarginStart(dp(5));r.addView(clear,p);icon(clear,"clear",false);clear.setContentDescription("پاک کردن جستجو");clear.setOnClickListener(v->field.setText(""));TextView empty=text(host,"موردی پیدا نشد. جستجو را پاک کنید.",13,muted,false);empty.setVisibility(View.GONE);field.addTextChangedListener(new TextWatcher(){public void beforeTextChanged(CharSequence s,int a,int c,int f){}public void onTextChanged(CharSequence s,int a,int b,int c){int shown=0;for(int i=0;i<rows.size();i++){boolean match=SearchFilter.matches(keys.get(i),s.toString());rows.get(i).setVisibility(match?View.VISIBLE:View.GONE);if(match)shown++;}empty.setVisibility(shown==0?View.VISIBLE:View.GONE);}public void afterTextChanged(Editable e){}});return field;}
 private boolean connectionStep;
 private LinearLayout connectionPage(String title,String detail){
   connectionStep=true;
   ((InputMethodManager)getSystemService(INPUT_METHOD_SERVICE)).hideSoftInputFromWindow(body.getWindowToken(),0);
   qr.setText("");
   body.removeAllViews();
   actions.clear();
   state(title,detail,false,false);
   LinearLayout content=card(body,surface);
   Button cancel=compact("لغو و بازگشت",false);
   body.addView(cancel,new LinearLayout.LayoutParams(-1,-2));
   cancel.setOnClickListener(v->{if(connectionStep&&v.isAttachedToWindow())home();});
   pendingScroll.scrollTo(0,0);
   return content;
 }
 private void manualPair(){
   LinearLayout form=connectionPage("ورود دستی امن","اطلاعات را از صفحهٔ جفت‌سازی رایانه وارد کن.");
   text(form,"نشانی و دو مقدار امنیتی را دقیقاً از صفحهٔ جفت‌سازی رایانه وارد کنید. IP به‌تنهایی اجازهٔ اتصال نمی‌دهد.",14,muted,false);
   EditText ip=input(form,"IP رایانه (مثلاً 192.168.1.2)",1,true);ip.setSingleLine(true);
   EditText port=input(form,"پورت HTTPS",1,true);port.setSingleLine(true);port.setInputType(InputType.TYPE_CLASS_NUMBER);port.setText("17484");
   EditText pin=input(form,"اثرانگشت SHA-256 (۶۴ نویسه)",2,true);pin.setFilters(new InputFilter[]{new InputFilter.LengthFilter(80)});
   EditText code=input(form,"کد یک‌بارمصرف (۴۸ نویسه)",2,true);code.setFilters(new InputFilter[]{new InputFilter.LengthFilter(64)});
   TextView validation=text(form,"",14,theme.error,false);
   validation.setAccessibilityLiveRegion(View.ACCESSIBILITY_LIVE_REGION_POLITE);
   button(form,"ادامه",true,()->{
     try{String payload=Pairing.manualPayload(ip.getText().toString(),port.getText().toString(),pin.getText().toString(),code.getText().toString());qr.setText(payload);pin.setText("");code.setText("");startPair();}
     catch(IllegalArgumentException ex){validation.setText("IP خصوصی، پورت 17484 و مقادیر امنیتی معتبر لازم‌اند.");}
   });
 }
 private void scan(String expectedHost){
   scanHost=expectedHost;
   startActivityForResult(new Intent(this,QrScanActivity.class),QR_SCAN);
 }
 private void discover(){
   connectionPage("جست‌وجو","رایانه‌های همین شبکه بررسی می‌شوند.");
   final int id=epoch;
   run("در حال یافتن H Suite","فقط شبکهٔ محلی؛ اطلاعات حساب یا فایل منتقل نمی‌شود.",false,()->{
     java.util.List<LanDiscovery.Host> hosts=LanDiscovery.find();
     ui(()->{if(epoch!=id)return;
       if(hosts.isEmpty()){home();state("رایانه پیدا نشد","جفت‌سازی را در H Center فعال کنید. در صورت محدودیت شبکه، از QR یا ورود دستی استفاده کنید.",true,false);return;}
       state("رایانه پیدا شد","روی رایانهٔ موردنظر بزن و نشان اتصال را تطبیق بده.",false,false);
       LinearLayout list=connectionPage("رایانه‌های نزدیک","رایانه را انتخاب کن و نشان اتصال را تطبیق بده.");
       for(LanDiscovery.Host host:hosts){
         String action=host.pin==null?"اسکن QR":"اتصال";
         Button device=compact(action+"  •  "+host.ip,false);
         icon(device,"desktop",false);
         list.addView(device,new LinearLayout.LayoutParams(-1,-2));
         gap(list,8);
         device.setOnClickListener(v->{
           if(busy||epoch!=id)return;

           if(host.pin==null)scan(host.ip);
           else reviewComputer(Pairing.nearby(host.ip,host.pin));
         });
       }


     });
   });
 }
 private void startPair(){
   final Pairing p;try{p=Pairing.parse(qr.getText().toString());}catch(Exception e){state("کد جفت‌سازی نامعتبر است","کد کامل HSUITE1 را از QR رایانه وارد کنید.",true,false);return;}
   reviewComputer(p);
 }
 private void reviewComputer(Pairing p){
   LinearLayout review=connectionPage("تأیید رایانه","فقط اگر نشانی زیر با رایانهٔ موردنظر یکی است، ادامه بده.");
   wizardStep.setText("گام ۲ از ۳  •  تأیید رایانه");
   text(review,p.ip,20,ink,true).setTextDirection(View.TEXT_DIRECTION_LTR);
   text(review,getPreferences(MODE_PRIVATE).getBoolean("shareDeviceIdentity",false)?"اجازهٔ معرفی گوشی برای ثبت اعتماد روشن است. برای تغییر آن برگرد.":"اجازهٔ ثبت اعتماد خاموش است.",14,muted,false);
   button(review,"تأیید و اتصال",true,()->connect(p));
 }
 private Pairing savedPc(){
   try{return Pairing.saved(getPreferences(MODE_PRIVATE).getString("trustedIp",""),getPreferences(MODE_PRIVATE).getString("trustedKeyPin",""));}
   catch(IllegalArgumentException e){return null;}
 }
 private void resumeTrusted(){if(connectionStep)return;Pairing p=savedPc();if(BrowserAccessPolicy.allowTrustedReconnect(page==Page.BROWSER,busy,session!=null,p!=null))connect(p);}
 private void connect(Pairing p){
   if(busy)return;
   connectionPage("شروع اتصال","در انتظار پاسخ رایانه…");
   wizardStep.setText("گام ۲ از ۳  •  تأیید اتصال");
   qr.setText("");
   Session next=new Session(p,android.os.SystemClock::elapsedRealtimeNanos);
   pendingSession=next;
   final int id=epoch;
   pendingScroll.fullScroll(View.FOCUS_UP);
   boolean shareIdentity=getPreferences(MODE_PRIVATE).getBoolean("shareDeviceIdentity",false);
   run("بررسی ارتباط امن","در حال ارتباط با رایانه و بررسی گواهی…",true,()->{
     String mark=next.comparison(shareIdentity);
     JSONObject info=next.pair(()->ui(()->{
       if(epoch!=id)return;
       if(p.trusted)state("اتصال مورد اعتماد","در حال اعتبارسنجی گوشی و رایانه…",false,true);
       else if(mark==null)state("منتظر تأیید رایانه","درخواست را در رایانه تأیید کن.",false,true);
       else state("\u200e"+mark,"فقط اگر همین نشان روی رایانه است، آنجا اتصال را تأیید کن.",false,true);
     }));
     ui(()->{
       if(epoch!=id){next.close();return;}
       connectionStep=false;session=next;
       pendingSession=null;
       String trustedPin=info.optString("trustedReconnect","");
       if(shareIdentity&&p.code==null&&trustedPin.matches("[0-9A-F]{64}")&&trustedPin.equals(p.observedKeyPin)){
         getPreferences(MODE_PRIVATE).edit().putString("trustedIp",p.ip).putString("trustedKeyPin",trustedPin).apply();
       }
       try{tools(info);}
       catch(RuntimeException e){
         reportStartup(e);
         compatibility=true;
         home();
         state("اتصال پایان یافت","رابط سازگار فعال شد. نشست تازه‌ای در رایانه بساز.",true,false);
       }
     });
   });
 }
 private void tools(JSONObject info){
   connectedInfo=info;shareOffered=false;health=SessionHealth.Result.OK;
   showPage(Page.DASHBOARD);
   checkSessionExpiry();scheduleHealth(0);
 }
 private LinearLayout dashboardGridRow;private int dashboardGridCount;
 private void destination(LinearLayout host,Page target,String icon,String title,String description){
   android.content.res.Configuration cfg=getResources().getConfiguration();
   boolean grid=VisualTheme.wideTiles(cfg.screenWidthDp,cfg.fontScale);
   LinearLayout holder=host;
   if(grid){
     if(dashboardGridRow==null||dashboardGridCount==2||host.getChildCount()==0||host.getChildAt(host.getChildCount()-1)!=dashboardGridRow){
       dashboardGridRow=row();dashboardGridRow.setGravity(Gravity.TOP);host.addView(dashboardGridRow,new LinearLayout.LayoutParams(-1,-2));dashboardGridCount=0;
     }
     holder=dashboardGridRow;
   }
   LinearLayout tile=card(holder,surface);
   if(grid){LinearLayout.LayoutParams p=new LinearLayout.LayoutParams(0,-2,1);p.bottomMargin=dp(9);if(dashboardGridCount==0)p.setMarginEnd(dp(7));tile.setLayoutParams(p);dashboardGridCount++;}
   View entry=modulePreview(tile,icon,title,description);
   if(entry instanceof LinearLayout){ImageView arrow=new ImageView(this);arrow.setImageDrawable(new SuiteIcon("arrow-left",muted));arrow.setImportantForAccessibility(View.IMPORTANT_FOR_ACCESSIBILITY_NO);
     ((LinearLayout)entry).addView(arrow,new LinearLayout.LayoutParams(dp(20),dp(20)));}
   tile.setMinimumHeight(dp(66));tile.setFocusable(true);
   tile.setContentDescription(title+"، "+description);entry.setImportantForAccessibility(View.IMPORTANT_FOR_ACCESSIBILITY_NO_HIDE_DESCENDANTS);
   if(!compatibility)tile.setBackground(focusSurface(surface,18,false));
   actions.add(tile);tile.setOnClickListener(v->{if(!busy)showPage(target);});
 }
 private void showPage(Page target){
   if(target==Page.BROWSER){showBrowser();return;}
   protectScreen();
   disposeBrowser();clearDownloadPage();
   if(session==null||session.isClosed()||session.remainingAudioMillis()<=0){
     home();
     state("اتصال پایان یافت","برای ادامه دوباره به رایانه متصل شو.",true,false);
     return;
   }
   page=target;
   JSONObject info=connectedInfo;
   String mode=info.optString("mode");
   String title=switch(page){
     case DASHBOARD->"کنترل‌پنل";
     case CONNECTION->"اتصال به رایانه";
     case MUSIC->"موسیقی روی گوشی";
     case MEDIA->"کنترل رسانهٔ رایانه";
     case DOWNLOADS->"دانلودها";
     case FILES->"ارسال و دریافت فایل";
     case SETTINGS->"تنظیمات دریافت";
     case STATUS->"وضعیت برنامه‌های رایانه";
     case GALLERY->"نگارخانه";
     case CLIPBOARD->"کلیپ‌بورد";
     case BROWSER->"مرورگر";
   };
   audioState=null;audioToggle=null;
   initialDownloads=null;
   layout(false,title,session.pairing.ip);if(health==SessionHealth.Result.UNREACHABLE)state("ارتباط موقتاً قطع است","در انتظار بازیابی نشست امن.",true,false);else state("جفت‌سازی موفق","فقط ابزارهای مجاز در رایانه فعال‌اند. مدت نشست حداکثر ۱۵ دقیقه.",false,false);
   panel.removeView(body);
   if(page!=Page.DASHBOARD)iconButton(panel,"بازگشت به کنترل‌پنل","home",false,()->showPage(Page.DASHBOARD));
   if(mode.equals("remote")&&(info.optBoolean("audio",false)||PlaybackService.owns(session))&&page!=Page.MUSIC){
     LinearLayout player=card(panel,raised);
     buildPlayer(player,info,false);
   }
   panel.addView(body,new LinearLayout.LayoutParams(-1,-2));
   if(page==Page.DASHBOARD){
     pendingCard(body);
     iconButton(body,"تقویم و اوقات شرعی (آفلاین)","calendar",false,()->startActivity(new Intent(this,CalendarActivity.class)));
     destination(body,Page.BROWSER,"browser","مرورگر","مرور وب و واگذاری لینک مستقیم به دانلود منیجر رایانه");
     if(mode.equals("dashboard")||mode.equals("remote")&&info.optBoolean("statusEnabled",false))destination(body,Page.STATUS,"desktop","وضعیت برنامه‌ها","مشاهدهٔ برنامه‌های متصل و تازه‌سازی");
     if(mode.equals("remote")){
       destination(body,Page.MUSIC,"music","موسیقی","گوش دادن روی گوشی و پخش در پس‌زمینه");
       destination(body,Page.MEDIA,"play","کنترل رسانه","پخش و کنترل آهنگ روی رایانه");
       destination(body,Page.DOWNLOADS,"receive","دانلودها","مدیریت و جست‌وجوی دانلودهای مجاز");
     }
     if(mode.equals("remote")||mode.equals("drop"))destination(body,Page.FILES,"file","فایل‌ها","ارسال، دریافت و پیشرفت انتقال");
     if(mode.equals("gallery")||mode.equals("remote"))destination(body,Page.GALLERY,"gallery","نگارخانه","مشاهده و ذخیرهٔ تصاویر انتخاب‌شده");
     if(session.canClipboard()||mode.equals("remote"))destination(body,Page.CLIPBOARD,"clipboard","کلیپ‌بورد","ارسال و دریافت متن با تأیید رایانه");
     if(session.canReadSelected()||session.canReadDownloads())destination(body,Page.SETTINGS,"lock","تنظیمات","انتخاب شیوهٔ ذخیرهٔ فایل دریافتی");
     destination(body,Page.CONNECTION,"wifi","اتصال","وضعیت نشست و قطع ارتباط");
   }
   if(page==Page.CONNECTION){
     LinearLayout connection=card(body,surface);
     text(connection,"وضعیت دسترسی",17,ink,true);
     chip(connection,session.pairing.trusted?"اتصال مورد اعتماد":"نشست موقت");
     text(connection,"دسترسی با پایان نشست یا بستن پنجرهٔ جفت‌سازی در رایانه قطع می‌شود.",14,muted,false);
     if(session.canManageDownloads())text(connection,session.canPhoneManageDownloads()?"مرکز دانلود: کنترل کامل گوشی مورد اعتماد":"مرکز دانلود: تأیید جداگانه در رایانه",13,muted,false);
     if(session.canClipboard())text(connection,"کلیپ‌بورد: هر تبادل با تأیید رایانه",13,muted,false);
     iconButton(connection,"قطع ارتباط","disconnect",false,()->{home();state("ارتباط قطع شد","برای نشست موقت تازه باید جفت‌سازی تازه در رایانه ایجاد شود؛ کد قبلی یک‌بارمصرف است.",false,false);});
   }
   if(page==Page.STATUS){LinearLayout c=card(body,surface);text(c,"▦  وضعیت H Suite",18,ink,true);gap(c,8);TextView box=text(c,"برای مشاهدهٔ برنامه‌های روشن، تازه‌سازی کنید.",15,muted,false);iconButton(c,"تازه‌سازی وضعیت","refresh",true,()->run("بررسی وضعیت","در حال دریافت فهرست برنامه‌ها…",false,()->{String value=session.get("/status");ui(()->box.setText(value.trim().isEmpty()?"برنامه‌ای گزارش نشده":value));}));}
   if(page==Page.MEDIA){
     LinearLayout media=card(body,surface);
     text(media,"کنترل موسیقی روی رایانه",18,ink,true);text(media,"این دکمه‌ها پخش رایانه را کنترل می‌کنند.",13,muted,false);
     iconPair(media,"پخش / مکث","play",()->control(1,"پخش یا مکث رایانه"),"توقف","stop",()->control(4,"توقف رایانه"));gap(media,7);
     iconPair(media,"قبلی","previous",()->control(3,"آهنگ قبلی"),"بعدی","next",()->control(2,"آهنگ بعدی"));
     LinearLayout sharing=card(body,surface);text(sharing,"اشتراک رسانه و متن",17,ink,true);
     text(sharing,"در همین نشست و بدون قطع پخش، ابزار دیگری را باز کن.",13,muted,false);
     iconPair(sharing,"نگارخانه","gallery",()->showPage(Page.GALLERY),"کلیپ‌بورد","clipboard",()->showPage(Page.CLIPBOARD));
     iconPair(sharing,"فایل‌ها","file",()->showPage(Page.FILES),"دانلودها","download",()->showPage(Page.DOWNLOADS));
   }
   if(page==Page.MUSIC){
     LinearLayout stream=card(body,surface);
     if(info.optBoolean("audio",false)||PlaybackService.owns(session))buildPlayer(stream,info,true);
     else text(stream,"در H.Remote اشتراک فهرست پخش را فعال کن و یک نشست تازه بساز.",14,muted,false);
     iconPair(stream,"نگارخانه","gallery",()->showPage(Page.GALLERY),"کلیپ‌بورد","clipboard",()->showPage(Page.CLIPBOARD));
   }
   if(page==Page.DOWNLOADS){
     LinearLayout downloads=card(body,surface);text(downloads,"مدیریت دانلود رایانه",17,ink,true);
     iconPair(downloads,"توقف موقت","pause",()->control(5,"توقف دانلودها"),"ادامه","play",()->control(6,"ادامه دانلودها"));
     if(session.canManageDownloads()){
       iconPair(downloads,"مرورگر","browser",this::showBrowser,"افزودن لینک","download",this::manualDownload);
       pendingCard(downloads);
     }
     if(session.canReadDownloads()){
       text(downloads,session.canManageDownloads()?"فهرست زندهٔ رایانه؛ روی فایل بزن تا گزینه‌های مجاز را ببینی.":"دانلودهای مجاز در این نشست • دریافت فایل کامل پس از تأیید رایانه",13,muted,false);
       LinearLayout list=vertical();
       iconButton(downloads,"تازه‌سازی فهرست دانلود","refresh",false,()->refreshDownloads(list));
       downloads.addView(list,new LinearLayout.LayoutParams(-1,-2));text(list,"در انتظار فهرست…",13,muted,false);
       downloadListHost=list;
       final Session current=session;final int requestEpoch=epoch;
       initialDownloads=()->{if(session==current&&epoch==requestEpoch&&!busy)refreshDownloads(list);};
     }else text(downloads,"برای دیدن فهرست دانلود و دریافت فایل‌ها، دسترسی مربوط به این نشست را در رایانه فعال کنید.",13,muted,false);

   }
   if((page==Page.GALLERY||page==Page.CLIPBOARD)&&mode.equals("remote"))
     iconButton(body,"بازگشت به کنترل رسانه","play",false,()->showPage(Page.MEDIA));
   if(page==Page.CLIPBOARD&&!session.canClipboard())
     text(card(body,surface),"برای تبادل متن، در پنجرهٔ کنترل و اشتراک رایانه مجوز کلیپ‌بورد را فعال و نشست تازه را آغاز کنید. متن بدون تأیید رایانه منتقل نمی‌شود.",14,muted,false);
   if(page==Page.GALLERY&&!session.canReadSelected())
     text(card(body,surface),"برای نمایش تصاویر، در پنجرهٔ کنترل و اشتراک رایانه مجوز اشتراک فایل را روشن و تصاویر موردنظر را انتخاب کنید؛ سپس نشست تازه را آغاز کنید. فقط تصاویر انتخاب‌شده قابل دریافت‌اند.",14,muted,false);
   if(page==Page.CLIPBOARD&&session.canClipboard()){LinearLayout c=card(body,surface);pendingCard(c);text(c,"▤  متن مشترک",18,ink,true);gap(c,8);text(c,"دریافت یا ارسال باید در رایانه تأیید شود.",13,muted,false);gap(c,8);clip=input(c,"متن برای تبادل",5,false);clip.setFilters(new InputFilter[]{new InputFilter.LengthFilter(8192)});
      button(c,"ارسال متن به رایانه",true,()->{String value=clip.getText().toString();if(RemoteLink.validSharedText(value))sendClipboard(value,false);});
      button(c,"چسباندن متن گوشی",false,()->{ClipData data=((ClipboardManager)getSystemService(CLIPBOARD_SERVICE)).getPrimaryClip();if(data!=null&&data.getItemCount()>0){CharSequence value=data.getItemAt(0).getText();if(value!=null&&RemoteLink.validSharedText(value.toString()))clip.setText(value);}});
      button(c,"دریافت متن از رایانه",false,()->{Session current=session;int id=epoch;EditText field=clip;run("دریافت متن",current.canPhoneManageClipboard()?"دریافت متن درخواستی…":"منتظر تأیید رایانه…",false,()->{String value=current.post("/clip/read","");if(value.length()>RemoteLink.MAX_TEXT)throw new IOException("Oversized clipboard");ui(()->{if(epoch==id&&page==Page.CLIPBOARD)field.setText(value);});});});
      button(c,"کپی متن در گوشی",false,()->{((ClipboardManager)getSystemService(CLIPBOARD_SERVICE)).setPrimaryClip(ClipData.newPlainText("H Suite",clip.getText().toString()));state("متن کپی شد","می‌توانید آن را در برنامهٔ موردنظرتان بچسبانید.",false,false);});}
   if(page==Page.FILES&&!session.canUpload()&&!session.canReadSelected())
     text(card(body,surface),"برای ارسال و دریافت مستقیم، اشتراک فایل را پیش از شروع نشست در H.Remote فعال کن.",14,muted,false);
   if((page==Page.FILES&&(session.canUpload()||session.canReadSelected()))
      ||(page==Page.GALLERY&&session.canReadSelected())||(page==Page.DOWNLOADS&&session.canReadDownloads())){
     LinearLayout progressCard=card(body,surface);text(progressCard,"پیشرفت انتقال فایل",17,ink,true);
     transferProgress=new ProgressBar(this,null,android.R.attr.progressBarStyleHorizontal);
     transferProgress.setMax(100);transferProgress.setProgressTintList(ColorStateList.valueOf(accent));
     progressCard.addView(transferProgress,new LinearLayout.LayoutParams(-1,dp(12)));
     transferDetails=text(progressCard,"آمادهٔ انتقال",13,muted,false);
     if(page==Page.DOWNLOADS){body.removeView(progressCard);body.addView(progressCard,0);}
   }
   if(page==Page.SETTINGS){
     LinearLayout settings=card(body,surface);text(settings,"تنظیمات دریافت",17,ink,true);
     text(settings,"محل پیش‌فرض: Downloads / H Suite. با فعال بودن پرسش می‌توانید نام و محل فایل را انتخاب کنید.",13,muted,false);
     android.widget.Switch ask=new android.widget.Switch(this);ask.setText("برای نام فایل و محل ذخیره از من بپرس");styleSwitch(ask);
     ask.setChecked(Build.VERSION.SDK_INT<29||getPreferences(MODE_PRIVATE).getBoolean("askReceiveName",true));
     ask.setEnabled(Build.VERSION.SDK_INT>=29);if(Build.VERSION.SDK_INT>=29)actions.add(ask);settings.addView(ask);
     if(Build.VERSION.SDK_INT>=29)ask.setOnCheckedChangeListener((v,checked)->getPreferences(MODE_PRIVATE).edit().putBoolean("askReceiveName",checked).apply());
     else text(settings,"در این نسخهٔ اندروید انتخاب محل ذخیره لازم است.",12,muted,false);
   }
   if(page==Page.FILES&&session.canUpload()){
     LinearLayout send=card(body,surface);text(send,"ارسال",18,ink,true);text(send,"فایل را انتخاب کن و انتقال را تأیید کن.",13,muted,false);
     iconButton(send,"ارسال فایل به رایانه","send",true,()->{Intent i=new Intent(Intent.ACTION_OPEN_DOCUMENT);i.setType("*/*");i.addCategory(Intent.CATEGORY_OPENABLE);openDocument(i,UPLOAD);});
   }
   if(page==Page.FILES&&session.canTrustedFiles()){
     LinearLayout selected=card(body,surface);text(selected,"دریافت از پوشهٔ اختصاصی رایانه",18,ink,true);
     text(selected,"فقط فایل‌هایی که روی رایانه در پوشهٔ HSuite / TrustedExchange / Outbox قرار داده‌ای. دریافت خودکار یا حذف فایل وجود ندارد.",13,muted,false);
     iconButton(selected,"مشاهده و تازه‌سازی فایل‌ها","receive",false,()->{
       Session current=session;int requestEpoch=epoch;
       run("فهرست فایل‌ها","در حال خواندن صندوق خروجی…",false,()->{
         JSONArray rows=current.listTrustedFiles();
         ui(()->{
           if(epoch!=requestEpoch||page!=Page.FILES||session!=current)return;
           if(rows.length()==0){state("فهرست خالی است","فایل مورد نظر را در صندوق خروجی رایانه قرار بده.",false,false);return;}
           String[] labels=new String[rows.length()];int[] ids=new int[rows.length()];
           for(int i=0;i<rows.length();i++){JSONObject row=rows.optJSONObject(i);if(row==null)return;ids[i]=row.optInt("id",-1);labels[i]=RemoteDownloadItem.safeName(row.optString("name"),"فایل");}
           dialog().setTitle("انتخاب فایل برای دریافت").setItems(labels,(d,w)->{if(ids[w]>0)fetch(ids[w],labels[w],false);}).setNegativeButton("لغو",null).show();
         });
       });
     });
   }
   JSONArray names=info.optJSONArray("names");
   if((page==Page.FILES||page==Page.GALLERY)&&session.canReadSelected()){
     LinearLayout selected=card(body,surface);boolean gallery=page==Page.GALLERY;
     int count=names==null?0:names.length();ArrayList<String> allNames=new ArrayList<>();
     for(int i=0;i<count;i++)allNames.add(RemoteDownloadItem.safeName(names.optString(i),"فایل "+(i+1)));
     java.util.List<Integer> indices=SelectedMedia.indices(allNames,gallery);
     text(selected,gallery?"تصاویر انتخاب‌شده":"دریافت",18,ink,true);
     text(selected,indices.isEmpty()?(gallery?"هنوز تصویر قابل نمایش در این نشست انتخاب نشده است.":"هنوز موردی در رایانه انتخاب نشده است."):indices.size()+" مورد انتخاب‌شده در این نشست",13,muted,false);
     ArrayList<View> results=new ArrayList<>();ArrayList<String> keys=new ArrayList<>();
     if(!indices.isEmpty()){gap(selected,8);search(selected,gallery?"جست‌وجوی تصاویر":"جستجو در موارد منتخب",results,keys);}
     for(int id:indices){
       String name=allNames.get(id);LinearLayout item=card(selected,raised);results.add(item);keys.add(name);
       TextView fileName=text(item,name,15,ink,true);fileName.setTextDirection(View.TEXT_DIRECTION_FIRST_STRONG);gap(item,5);
       if(gallery)iconPair(item,"نمایش تصویر","gallery",()->fetch(id,name,true),"ذخیره","receive",()->fetch(id,name,false));
       else iconButton(item,"دریافت فایل","receive",false,()->fetch(id,name,false));
     }
   }
   mount();scheduleDownloads();
   if(!busy&&initialDownloads!=null){
     Runnable first=initialDownloads;
     initialDownloads=null;
     first.run();
   }else if(!busy&&pendingShare!=null&&!shareOffered)offerPendingShare();
 }

 private void disposeBrowser(){
   hideBrowserTabs();browserContent=null;browserChromeRoot=null;browserHomeTabs.clear();
   for(SecureBrowserView tab:browserTabs)tab.close();browserTabs.clear();secureBrowser=null;browserPcActions.clear();browserPcButton=null;
   browserChromeRoot=null;browserWebHost=null;browserLanding=null;browserStart=null;browserFindRow=null;browserAddress=null;
 }
 private boolean browserDownloadPermissionMissing(){
   Session pc=session;return pc!=null&&BrowserAccessPolicy.remoteDownloadPermissionMissing(true,pc.isClosed(),pc.remainingAudioMillis(),pc.canManageDownloads(),health==SessionHealth.Result.OK);
 }
 private void browserDownloadPermissionHelp(){state("مرکز دانلود در این نشست فعال نیست","در رایانه H Studio و DownloadManagerH را باز کنید؛ در کنترل و اشتراک مرکز دانلود را فعال کنید و نشست جدید بسازید. سپس دوباره روی دانلود بزنید.",true,false);}
 private boolean browserRemoteReady(){Session pc=session;return pc!=null&&health!=SessionHealth.Result.UNREACHABLE&&BrowserAccessPolicy.remoteDownloadReady(true,pc.isClosed(),pc.remainingAudioMillis(),pc.canManageDownloads());}
 private void openIndependentBrowser(){
   if(page==Page.BROWSER)return;
   // A browser action must not wait for discovery or trusted reconnect. Only unfinished
   // PC work is abandoned; the epoch suppresses delayed dialogs and dashboard replacement.
   if(session==null&&(busy||pendingSession!=null)){
     epoch++;documents.reset();initialDownloads=null;closeSessions();scanHost=null;busy=false;discard();
   }
   showBrowser();
 }
 private void browserPcLost(String message){
   epoch++;documents.reset();initialDownloads=null;closeSessions();connectedInfo=null;shareOffered=false;discard();
   setBusy(false);state("رایانه قطع شد؛ مرورگر فعال است",message,false,false);
 }
 private void connectFromBrowser(){
   if(busy)return;
   dialog().setTitle("اتصال اختیاری رایانه").setMessage("برای مرور اینترنت اتصال رایانه لازم نیست. برای مدیریت دانلود رایانه، به صفحه اتصال برو؛ زبانه‌های باز بسته می‌شوند و نشانک‌ها و تاریخچه باقی می‌مانند.")
       .setNegativeButton("ادامهٔ مرور",null).setPositiveButton("رفتن به اتصال",(d,w)->home()).show();
 }

 private android.content.SharedPreferences browserPrefs(){return getSharedPreferences("browser-local",MODE_PRIVATE);}
 private boolean browserHistoryEnabled(){return browserPrefs().getBoolean("history-enabled",true);}
 private java.util.List<String> browserEntries(boolean bookmarks){return BrowserLibrary.read(browserPrefs().getString(bookmarks?"bookmarks":"history",""),bookmarks?BrowserLibrary.MAX_BOOKMARKS:BrowserLibrary.MAX_HISTORY);}
 private void writeBrowserEntries(boolean bookmarks,java.util.List<String> rows){browserPrefs().edit().putString(bookmarks?"bookmarks":"history",BrowserLibrary.write(rows,bookmarks?BrowserLibrary.MAX_BOOKMARKS:BrowserLibrary.MAX_HISTORY)).apply();}
 private void browserVisited(String url){if(browserHistoryEnabled()){String origin=BrowserLibrary.origin(url);if(origin!=null){browserResume=origin;writeBrowserEntries(false,BrowserLibrary.prepend(browserEntries(false),origin,BrowserLibrary.MAX_HISTORY));}}}
 private void browserBookmark(){
   if(secureBrowser==null)return;String url=BrowserLibrary.safeUrl(secureBrowser.url());
   if(url==null){state("نشانک ذخیره نشد","صفحه‌ای با پیوند HTTPS بدون پارامتر یا بخش خصوصی را باز کن.",true,false);return;}
   boolean exists=browserEntries(true).contains(url);
   dialog().setTitle(exists?"حذف نشانک؟":"ذخیره نشانک؟").setMessage(url+"\n\nفقط روی همین گوشی نگهداری می‌شود.")
     .setNegativeButton("لغو",null).setPositiveButton(exists?"حذف":"ذخیره",(d,w)->{
       java.util.List<String> rows=browserEntries(true);if(exists)rows.remove(url);else rows=BrowserLibrary.prepend(rows,url,BrowserLibrary.MAX_BOOKMARKS);
       writeBrowserEntries(true,rows);state(exists?"نشانک حذف شد":"نشانک ذخیره شد","این اطلاعات فقط در گوشی است.",false,false);}).show();
 }
 private void browserCollection(boolean bookmarks){
   java.util.List<String> rows=browserEntries(bookmarks);ArrayList<String> labels=new ArrayList<>();
   for(String url:rows)labels.add(BrowserLibrary.label(url));
   if(!rows.isEmpty())labels.add(bookmarks?"مدیریت و حذف نشانک‌ها":"پاک کردن تاریخچه");
   if(labels.isEmpty()){dialog().setTitle(bookmarks?"نشانک‌ها":"تاریخچهٔ سایت‌ها").setMessage(bookmarks?"هنوز نشانکی اضافه نشده. از گزینه‌های مرورگر ذخیره کن.":"هنوز سایتی در تاریخچهٔ محلی ثبت نشده.").setPositiveButton("بستن",null).show();return;}
   String[] kinds=new String[labels.size()];java.util.Arrays.fill(kinds,bookmarks?"bookmark":"history");kinds[kinds.length-1]="delete";dialog().setTitle(bookmarks?"نشانک‌ها":"تاریخچهٔ سایت‌ها").setAdapter(browserIconRows(labels.toArray(new String[0]),kinds),(d,i)->{
     if(i<rows.size())browserLoad(rows.get(i));else if(bookmarks){
       String[] deleteKinds=new String[rows.size()];java.util.Arrays.fill(deleteKinds,"delete");dialog().setTitle("حذف یک نشانک").setAdapter(browserIconRows(labels.subList(0,rows.size()).toArray(new String[0]),deleteKinds),(x,j)->{java.util.List<String> now=browserEntries(true);now.remove(rows.get(j));writeBrowserEntries(true,now);browserCollection(true);}).setNegativeButton("بستن",null).show();
     }else clearBrowserHistory();
   }).setNegativeButton("بستن",null).show();
 }
 private void clearBrowserHistory(){
   dialog().setTitle("پاک کردن تاریخچهٔ محلی؟").setMessage("فهرست سایت‌های ثبت‌شده و پیشنهاد ادامه پاک می‌شوند؛ نشانک‌ها، کوکی‌ها و ورودهای وب حذف نمی‌شوند.").setNegativeButton("لغو",null)
     .setPositiveButton("پاک کردن",(d,w)->{writeBrowserEntries(false,new ArrayList<>());browserResume=null;state("تاریخچه پاک شد","نشانک‌ها و اطلاعات ورود تغییری نکردند.",false,false);if(browserShowingStart)renderBrowserStart();}).show();
 }
 private void browserPrivacy(){
   LinearLayout content=vertical();content.setPadding(dp(20),dp(10),dp(20),dp(10));text(content,"فقط نام سایت‌ها در تاریخچهٔ محلی ذخیره می‌شود؛ نه عبارت جست‌وجو، پارامترها یا محتوای صفحه. نشانک‌ها را خودت انتخاب می‌کنی.",14,ink,false);
   Switch history=new Switch(this);history.setText("ثبت تاریخچهٔ سایت‌ها");history.setTextColor(ink);history.setMinHeight(dp(48));history.setChecked(browserHistoryEnabled());content.addView(history,new LinearLayout.LayoutParams(-1,-2));
   text(content,"خاموش کردن تاریخچه، حالت ناشناس نیست؛ وب‌سایت‌ها همچنان می‌توانند کوکی و دادهٔ ورود خود را در WebView نگه دارند. تاریخچه و نشانک هیچ‌گاه به رایانه فرستاده نمی‌شوند.",13,muted,false);
   dialog().setTitle("حریم خصوصی مرورگر").setView(content).setNegativeButton("لغو",null).setPositiveButton("ذخیره",(d,w)->{browserPrefs().edit().putBoolean("history-enabled",history.isChecked()).apply();if(!history.isChecked())browserResume=null;if(browserShowingStart)renderBrowserStart();}).setNeutralButton("پاک کردن تاریخچه",(d,w)->clearBrowserHistory()).show();
 }
 private void browserLoad(String url){
   if(secureBrowser==null){state("مرورگر آماده نیست","از دکمه تلاش دوباره در صفحه آغاز استفاده کن.",true,false);return;}try{browserShowingStart=false;secureBrowser.load(url);renderBrowserTab();}
   catch(IllegalArgumentException e){state("پیوند قابل باز شدن نیست","فقط نشانی عمومی HTTPS مجاز است.",true,false);}
 }
 private record BrowserControl(String label,String kind,boolean primary,boolean light) {}
 private ImageButton browserIconButton(String name,String kind,boolean primary){
   ImageButton b=new ImageButton(this);b.setMinimumWidth(dp(BrowserToolbar.TARGET_DP));b.setMinimumHeight(dp(BrowserToolbar.TARGET_DP));b.setPadding(dp(10),dp(10),dp(10),dp(10));b.setScaleType(ImageView.ScaleType.CENTER);b.setFocusable(true);
   setBrowserIcon(b,name,kind,primary);return b;
 }
 private void setBrowserIcon(ImageButton b,String name,String kind,boolean primary){
   BrowserControl fresh=new BrowserControl(name,kind,primary,light);if(fresh.equals(b.getTag()))return;
   b.setTag(fresh);b.setContentDescription(name);b.setTooltipText(name);
   b.setBackground(focusSurface(primary?accent:surface,13,primary));
   b.setImageDrawable(new SuiteIcon(kind,primary?onAccent:ink,dp(24)));
   b.setImageAlpha(b.isEnabled()?255:110);
 }
 private void styleBrowserInput(EditText input){
   input.setTextColor(ink);input.setHintTextColor(muted);if(input==browserAddress){StateListDrawable pill=new StateListDrawable();GradientDrawable focused=rounded(surface,24,theme.focus);focused.setStroke(dp(2),theme.focus);pill.addState(new int[]{android.R.attr.state_focused},focused);pill.addState(new int[]{},rounded(raised,24,stroke));input.setBackground(pill);}else input.setBackground(focusField());
   SuiteIcon graphic=new SuiteIcon("search",muted);graphic.setBounds(0,0,dp(18),dp(18));input.setCompoundDrawablesRelative(graphic,null,null,null);input.setCompoundDrawablePadding(dp(6));
 }
 private ImageButton browserButton(LinearLayout host,String name,String kind,boolean primary,boolean stacked,Runnable action){
   ImageButton b=browserIconButton(name,kind,primary);LinearLayout.LayoutParams lp=new LinearLayout.LayoutParams(0,dp(BrowserToolbar.TARGET_DP),1);lp.setMarginEnd(dp(BrowserToolbar.NAV_GAP_DP));host.addView(b,lp);
   boolean remote="download".equals(kind)||"list".equals(kind);if(remote)browserPcActions.add(b);b.setOnClickListener(v->{if(!busy||!remote)action.run();});actions.add(b);return b;
 }
 private void refreshBrowserTheme(){
   palette();browserChromeRoot.setBackgroundColor(background);for(View v:actions)if(v instanceof ImageButton b&&b.getTag() instanceof BrowserControl c)setBrowserIcon(b,c.label,c.kind,c.primary);
   for(TextView t:new TextView[]{browserTitle,browserError,statusTitle})if(t!=null)t.setTextColor(ink);
   for(TextView t:new TextView[]{browserConnection,browserFindCount,status})if(t!=null)t.setTextColor(muted);
   if(statusMark!=null)statusMark.setTextColor(accent);if(browserAddress!=null)styleBrowserInput(browserAddress);if(browserFind!=null)styleBrowserInput(browserFind);
   if(browserProgress!=null)browserProgress.setProgressTintList(ColorStateList.valueOf(accent));if(spinner!=null)spinner.setIndeterminateTintList(ColorStateList.valueOf(accent));
   for(SecureBrowserView tab:browserTabs)tab.view().setBackgroundColor(surface);
   renderBrowserStart();renderBrowserTab();if(browserTabsOverview!=null)renderBrowserTabsOverview();styleBrowserBars(browserChromeRoot);
 }
 private void styleBrowserBars(View root){root.post(()->{if(!root.isAttachedToWindow())return;if(Build.VERSION.SDK_INT>=30){WindowInsetsController c=root.getWindowInsetsController();if(c!=null){int flags=WindowInsetsController.APPEARANCE_LIGHT_STATUS_BARS|WindowInsetsController.APPEARANCE_LIGHT_NAVIGATION_BARS;c.setSystemBarsAppearance(light?flags:0,flags);}}else getWindow().getDecorView().setSystemUiVisibility(light?View.SYSTEM_UI_FLAG_LIGHT_STATUS_BAR|View.SYSTEM_UI_FLAG_LIGHT_NAVIGATION_BAR:0);});}
 private ArrayAdapter<String> browserIconRows(String[] labels,String[] kinds){
   return new ArrayAdapter<String>(this,android.R.layout.simple_list_item_1,labels){
     @Override public View getView(int position,View convert,ViewGroup parent){
       TextView row=convert instanceof TextView?(TextView)convert:new TextView(MainActivity.this);
       row.setText(getItem(position));row.setTextColor(ink);row.setTextSize(15);row.setLayoutDirection(View.LAYOUT_DIRECTION_RTL);row.setTextDirection(View.TEXT_DIRECTION_FIRST_STRONG);row.setGravity(Gravity.CENTER_VERTICAL|Gravity.START);
       row.setMinHeight(dp(52));row.setPaddingRelative(dp(20),dp(8),dp(20),dp(8));row.setMaxLines(3);row.setEllipsize(TextUtils.TruncateAt.END);
       SuiteIcon graphic=new SuiteIcon(kinds[position],ink);graphic.setBounds(0,0,dp(22),dp(22));row.setCompoundDrawablesRelative(graphic,null,null,null);row.setCompoundDrawablePadding(dp(12));return row;
     }
   };
 }

 private void renderBrowserStart(){
   if(browserStart==null)return;actions.removeIf(v->{for(ViewParent parent=v.getParent();parent!=null;parent=parent.getParent())if(parent==browserStart)return true;return false;});browserStart.removeAllViews();LinearLayout c=card(browserStart,surface);
   if(secureBrowser==null){text(c,"موتور مرورگر آماده نیست",16,ink,true);text(c,"برای باز کردن سایت‌ها Android System WebView را بررسی کن. نشانک‌ها و تاریخچه روی گوشی باقی مانده‌اند.",13,muted,false);iconButton(c,"تلاش دوباره برای مرورگر","refresh",true,this::newBrowserTab);gap(c,8);}text(c,"مرور اینترنت، مستقل از رایانه",22,ink,true);text(c,"با اینترنت گوشی نشانی یا عبارت را بالا وارد کن. دانلود روی رایانه تنها یک امکان اختیاری است.",14,muted,false);gap(c,8);
   if(browserHistoryEnabled()&&browserResume!=null){
     String resume=browserResume;iconButton(c,"ادامهٔ آخرین سایت: "+BrowserLibrary.label(resume),"browser",false,()->browserLoad(resume));}
   iconPair(c,"نشانک‌ها","bookmark",()->browserCollection(true),"تاریخچه","history",()->browserCollection(false));
   iconButton(c,"حریم خصوصی مرورگر","lock",false,this::browserPrivacy);
   gap(c,8);text(c,"مرور درون گوشی",14,ink,true);text(c,"اینترنت گوشی برای باز کردن سایت‌ها لازم است. بدون اینترنت، نشانک‌ها و فهرست سایت‌ها در همین گوشی در دسترس‌اند؛ محتوای کامل صفحات آفلاین ذخیره نمی‌شود. برای دانلود روی رایانه فقط لینک عمومی با تأیید ارسال می‌شود.",13,muted,false);
 }
 private void renderBrowserTab(){
   if(page!=Page.BROWSER||secureBrowser==null||browserWebHost==null)return;
   SecureBrowserView tab=secureBrowser;boolean start=browserShowingStart||(tab.url()==null&&!tab.loading()&&tab.error().isEmpty());
   browserLanding.setVisibility(start?View.VISIBLE:View.GONE);tab.view().setVisibility(start?View.GONE:View.VISIBLE);
   browserProgress.setProgress(tab.progress());browserProgress.setVisibility(tab.loading()&&!start?View.VISIBLE:View.GONE);
   browserPrev.setEnabled(tab.canBack());browserNext.setEnabled(tab.canForward());browserRefresh.setEnabled(true);
   browserPrev.setImageAlpha(tab.canBack()?255:110);browserNext.setImageAlpha(tab.canForward()?255:110);
   browserConnection.setTooltipText(browserConnection.getText());
   String refreshLabel=tab.loading()?"توقف بارگذاری":"بارگذاری دوباره";setBrowserIcon(browserRefresh,refreshLabel,tab.loading()?"stop":"refresh",false);
   setBrowserIcon(browserTabButton,"زبانه‌ها، "+browserTabs.size(),BrowserToolbar.tabIcon(browserTabs.size()),false);
   browserTitle.setText(start?"مرورگر H Suite":tab.title().isEmpty()?"مرورگر H Suite":tab.title());
   browserError.setText(tab.error());browserError.setVisibility(tab.error().isEmpty()||start?View.GONE:View.VISIBLE);
   browserRetry.setVisibility(tab.error().isEmpty()||start?View.GONE:View.VISIBLE);
   boolean remote=browserRemoteReady();BrowserAccessPolicy.PhoneNetwork network=BrowserConnectivity.state(this);
   browserConnection.setText((network==BrowserAccessPolicy.PhoneNetwork.OFFLINE?"اینترنت گوشی قطع":"مرور مستقل")+(remote?" • رایانه آماده":" • بدون نیاز به رایانه"));browserConnection.setTooltipText(browserConnection.getText());
   if(browserPcButton!=null)setBrowserIcon(browserPcButton,remote?"فهرست دانلود رایانه":"اتصال اختیاری برای دانلود رایانه",remote?"list":"desktop",false);
 }
 private void browserSelect(SecureBrowserView tab){
   if(tab==secureBrowser){renderBrowserTab();return;}
   if(secureBrowser!=null){if(browserShowingStart)browserHomeTabs.add(secureBrowser);else browserHomeTabs.remove(secureBrowser);secureBrowser.active(false);secureBrowser.view().setVisibility(View.GONE);}
   secureBrowser=tab;browserShowingStart=browserHomeTabs.contains(tab)||tab.url()==null&&!tab.loading()&&tab.error().isEmpty();if(browserFindRow!=null)hideBrowserFind();
   tab.active(true);renderBrowserTab();if(browserShowingStart)renderBrowserStart();
 }
 private void newBrowserTab(){
   if(browserTabs.size()>=BrowserLibrary.MAX_TABS){state("حد زبانه‌ها","برای سبک ماندن برنامه تا سه زبانه هم‌زمان باز است؛ یک زبانه را ببند.",false,false);return;}
   android.webkit.WebView web=null;SecureBrowserView tab=null;
   try{
     web=new android.webkit.WebView(this);web.setBackgroundColor(surface);web.setVisibility(View.GONE);
     // Configure all security settings before mounting; never fall back to an insecure WebView.
     tab=new SecureBrowserView(this,web,browserAddress,new SecureBrowserView.Listener(){
       public void download(String url){if(page==Page.BROWSER&&!busy&&(unavailableDownloadDialog==null||!unavailableDownloadDialog.isShowing()))confirmEnqueue(url,false);}
       public void downloadUnavailable(DownloadOffer.Unavailable reason){if(page==Page.BROWSER&&!busy)showUnavailableDownload(reason);}
       public void message(String title,String body,boolean error){if(page==Page.BROWSER&&!busy)state(title,body,error,false);}
       public void updated(SecureBrowserView tab){if(tab==secureBrowser)renderBrowserTab();}
       public void visited(String url){browserVisited(url);}
       public boolean popup(android.os.Message result){
         if(page!=Page.BROWSER||busy||!(result.obj instanceof android.webkit.WebView.WebViewTransport))return false;
         if(browserTabs.size()>=BrowserLibrary.MAX_TABS){state("ظرفیت زبانه‌ها پر است","یک زبانه را ببند و دوباره روی لینک بزن.",false,false);return false;}
         int before=browserTabs.size();newBrowserTab();
         if(browserTabs.size()!=before+1||secureBrowser==null)return false;
         browserShowingStart=false;renderBrowserTab();
         ((android.webkit.WebView.WebViewTransport)result.obj).setWebView(secureBrowser.view());result.sendToTarget();return true;
       }
       public void crashed(SecureBrowserView tab){if(page==Page.BROWSER){boolean current=tab==secureBrowser;browserTabs.remove(tab);browserHomeTabs.remove(tab);if(current){secureBrowser=null;if(browserTabs.isEmpty())newBrowserTab();else browserSelect(browserTabs.get(0));}if(secureBrowser!=null)renderBrowserTab();if(browserTabsOverview!=null)renderBrowserTabsOverview();state("زبانه بسته شد","موتور مرورگر متوقف شد؛ دوباره زبانه را باز کن.",true,false);}}
     });browserWebHost.addView(web,new FrameLayout.LayoutParams(-1,-1));
   }catch(RuntimeException|LinkageError problem){
     android.util.Log.w("HSuiteBrowser","WebView configuration failed: "+problem.getClass().getSimpleName());
     // A partly configured view must never remain mounted or carry on with network requests.
     if(web!=null){
       try{web.stopLoading();}catch(RuntimeException|LinkageError ignored){}
       try{ViewParent parent=web.getParent();if(parent instanceof ViewGroup)((ViewGroup)parent).removeView(web);}catch(RuntimeException|LinkageError ignored){}
       try{web.destroy();}catch(RuntimeException|LinkageError ignored){}
     }
     if(secureBrowser==null){
       browserShowingStart=true;browserLanding.setVisibility(View.VISIBLE);browserProgress.setVisibility(View.GONE);
       browserPrev.setEnabled(false);browserNext.setEnabled(false);browserRefresh.setEnabled(false);
       setBrowserIcon(browserTabButton,"زبانه‌ها، "+browserTabs.size(),"tabs",false);renderBrowserStart();
     }
     state("مرورگر در دسترس نیست","Android System WebView را بررسی کن و دوباره تلاش کن. نشانک‌ها و تاریخچه همچنان در گوشی در دسترس‌اند.",true,false);return;
   }
   browserTabs.add(tab);browserSelect(tab);
 }

 private void closeBrowserTab(SecureBrowserView old){
   if(old==null)return;int index=browserTabs.indexOf(old);if(index<0)return;
   boolean current=old==secureBrowser;if(current)secureBrowser=null;
   browserTabs.remove(old);browserHomeTabs.remove(old);old.close();
   if(current){if(browserTabs.isEmpty())newBrowserTab();else browserSelect(browserTabs.get(BrowserToolbar.neighborAfterClose(index,browserTabs.size())));}
   if(secureBrowser!=null)renderBrowserTab();
   if(browserTabsOverview!=null)renderBrowserTabsOverview();
 }
 private void showBrowserTabs(){
   if(browserChromeRoot==null||browserContent==null||browserTabsOverview!=null)return;
   hideBrowserFind();browserAddress.clearFocus();
   ((InputMethodManager)getSystemService(INPUT_METHOD_SERVICE)).hideSoftInputFromWindow(browserAddress.getWindowToken(),0);
   browserTabsOverview=vertical();browserTabsOverview.setLayoutDirection(View.LAYOUT_DIRECTION_RTL);
   browserContent.setImportantForAccessibility(View.IMPORTANT_FOR_ACCESSIBILITY_NO_HIDE_DESCENDANTS);
   browserContent.setVisibility(View.INVISIBLE);
   browserChromeRoot.addView(browserTabsOverview,new FrameLayout.LayoutParams(-1,-1));
   renderBrowserTabsOverview();
 }
 private void hideBrowserTabs(){
   if(browserTabsOverview!=null&&browserChromeRoot!=null)browserChromeRoot.removeView(browserTabsOverview);
   browserTabsOverview=null;
   if(browserContent!=null){browserContent.setVisibility(View.VISIBLE);browserContent.setImportantForAccessibility(View.IMPORTANT_FOR_ACCESSIBILITY_AUTO);}
 }
 private String browserTabTitle(SecureBrowserView tab){
   boolean home=tab==secureBrowser?browserShowingStart:browserHomeTabs.contains(tab);
   if(home||tab.url()==null&&!tab.loading())return "زبانه جدید";
   String label=tab.title();if(label==null||label.trim().isEmpty())label=BrowserLibrary.label(tab.url());
   return label==null||label.trim().isEmpty()?"در حال بارگذاری":label;
 }
 private void renderBrowserTabsOverview(){
   LinearLayout overview=browserTabsOverview;if(overview==null)return;
   overview.removeAllViews();overview.setBackgroundColor(background);overview.setPadding(dp(8),dp(4),dp(8),dp(4));
   LinearLayout header=row();overview.addView(header,new LinearLayout.LayoutParams(-1,-2));
   ImageButton add=browserIconButton("زبانه جدید","add",true);boolean room=BrowserToolbar.canAddTab(browserTabs.size());add.setEnabled(room);
   header.addView(add,new LinearLayout.LayoutParams(dp(48),dp(48)));add.setOnClickListener(v->{if(!room)return;int before=browserTabs.size();newBrowserTab();if(browserTabs.size()>before)hideBrowserTabs();});
   TextView title=label("زبانه‌ها  •  "+browserTabs.size(),18,ink,true);title.setGravity(Gravity.CENTER);
   header.addView(title,new LinearLayout.LayoutParams(0,-2,1));
   ImageButton done=browserIconButton("بازگشت به مرورگر","arrow-left",false);header.addView(done,new LinearLayout.LayoutParams(dp(48),dp(48)));done.setOnClickListener(v->hideBrowserTabs());
   if(!room)text(overview,"برای باز کردن زبانه تازه، یکی از زبانه‌ها را ببندید.",12,muted,false);
   ScrollView scroll=new ScrollView(this);scroll.setFillViewport(true);overview.addView(scroll,new LinearLayout.LayoutParams(-1,0,1));
   LinearLayout grid=vertical();grid.setPadding(0,dp(8),0,dp(12));scroll.addView(grid,new ScrollView.LayoutParams(-1,-2));
   int columns=BrowserToolbar.overviewColumns(getResources().getConfiguration().screenWidthDp);LinearLayout gridRow=null;
   for(int i=0;i<browserTabs.size();i++){
     if(i%columns==0){gridRow=row();gridRow.setGravity(Gravity.TOP);grid.addView(gridRow,new LinearLayout.LayoutParams(-1,-2));}
     SecureBrowserView tab=browserTabs.get(i);boolean selected=tab==secureBrowser;
     LinearLayout tile=vertical();tile.setBackground(rounded(surface,15,selected?accent:stroke));tile.setPadding(dp(4),0,dp(4),dp(4));
     LinearLayout.LayoutParams tp=new LinearLayout.LayoutParams(0,-2,1);tp.setMargins(dp(3),0,dp(3),dp(8));gridRow.addView(tile,tp);
     LinearLayout top=row();tile.addView(top,new LinearLayout.LayoutParams(-1,-2));
     ImageView siteIcon=new ImageView(this);android.graphics.Bitmap favicon=tab.view().getFavicon();if(favicon!=null&&!favicon.isRecycled()&&favicon.getWidth()<=256&&favicon.getHeight()<=256)siteIcon.setImageBitmap(favicon);else siteIcon.setImageDrawable(new SuiteIcon("browser",muted,dp(18)));siteIcon.setScaleType(ImageView.ScaleType.FIT_CENTER);siteIcon.setImportantForAccessibility(View.IMPORTANT_FOR_ACCESSIBILITY_NO);LinearLayout.LayoutParams fp=new LinearLayout.LayoutParams(dp(22),dp(22));fp.setMarginEnd(dp(4));top.addView(siteIcon,fp);
     TextView tabTitle=label(browserTabTitle(tab),13,ink,true);tabTitle.setMaxLines(1);tabTitle.setEllipsize(TextUtils.TruncateAt.END);tabTitle.setTextDirection(View.TEXT_DIRECTION_FIRST_STRONG);
     top.addView(tabTitle,new LinearLayout.LayoutParams(0,-2,1));
     ImageButton close=browserIconButton("بستن "+browserTabTitle(tab),"clear",false);top.addView(close,new LinearLayout.LayoutParams(dp(48),dp(48)));close.setPadding(dp(15),dp(15),dp(15),dp(15));close.setImageDrawable(new SuiteIcon("clear",ink,dp(18)));close.setOnClickListener(v->closeBrowserTab(tab));
     LinearLayout preview=vertical();preview.setPadding(dp(8),dp(8),dp(8),dp(8));preview.setGravity(Gravity.CENTER);preview.setMinimumHeight(dp(BrowserToolbar.overviewPreviewDp(getResources().getConfiguration().screenWidthDp)));
     preview.setBackground(focusSurface(raised,13,false));preview.setFocusable(true);preview.setContentDescription((selected?"زبانه فعال، ":"باز کردن زبانه، ")+browserTabTitle(tab));
     preview.setSelected(selected);preview.setOnClickListener(v->{if(browserTabs.contains(tab)){browserSelect(tab);hideBrowserTabs();}});
     tile.addView(preview,new LinearLayout.LayoutParams(-1,-2));
     ImageView globe=new ImageView(this);globe.setImageDrawable(new SuiteIcon(browserHomeTabs.contains(tab)||(tab==secureBrowser&&browserShowingStart)||tab.url()==null?"home":"browser",selected?accent:muted,dp(28)));globe.setImportantForAccessibility(View.IMPORTANT_FOR_ACCESSIBILITY_NO);preview.addView(globe,new LinearLayout.LayoutParams(dp(28),dp(28)));
     gap(preview,7);boolean home=tab==secureBrowser?browserShowingStart:browserHomeTabs.contains(tab);String site=home?null:BrowserLibrary.origin(tab.url());TextView domain=label(site==null?"زبانه جدید":BrowserLibrary.label(site),12,muted,false);
     domain.setMaxLines(2);domain.setEllipsize(TextUtils.TruncateAt.END);domain.setTextDirection(View.TEXT_DIRECTION_FIRST_STRONG);domain.setGravity(Gravity.CENTER);preview.addView(domain,new LinearLayout.LayoutParams(-1,-2));
     TextView active=label(selected?"● فعال":"باز کردن",11,selected?accent:ink,true);active.setGravity(Gravity.CENTER);preview.addView(active,new LinearLayout.LayoutParams(-1,-2));
   }
   if(gridRow!=null){for(int blank=browserTabs.size()%columns;blank>0&&blank<columns;blank++){View spacer=new View(this);LinearLayout.LayoutParams pp=new LinearLayout.LayoutParams(0,1,1);pp.setMargins(dp(3),0,dp(3),0);gridRow.addView(spacer,pp);}}
   if(browserTabs.isEmpty())text(grid,"هنوز زبانه‌ای باز نیست. با + زبانه تازه بسازید.",14,muted,false);
 }
 private void hideBrowserFind(){
   if(browserFindRow!=null){browserFindRow.setVisibility(View.GONE);browserFind.setText("");browserFind.clearFocus();((InputMethodManager)getSystemService(INPUT_METHOD_SERVICE)).hideSoftInputFromWindow(browserFind.getWindowToken(),0);}
   if(secureBrowser!=null)secureBrowser.clearFind();
 }
 private void showBrowserFind(){
   if(secureBrowser==null||secureBrowser.url()==null||browserShowingStart){state("ابتدا صفحه‌ای باز کن","جست‌وجو در متن صفحهٔ بازشده انجام می‌شود.",false,false);return;}
   browserFindRow.setVisibility(View.VISIBLE);browserFind.requestFocus();((InputMethodManager)getSystemService(INPUT_METHOD_SERVICE)).showSoftInput(browserFind,InputMethodManager.SHOW_IMPLICIT);
 }
 private void browserMenu(){
   if(secureBrowser==null)return;boolean desktop=secureBrowser.desktop();
   String[] opts={"نشانک‌ها","افزودن یا حذف نشانک","تاریخچه","جست‌وجو در صفحه",desktop?"نمای موبایل":"نمای رومیزی","کپی نشانی صفحه","حریم خصوصی","اشتراک در انتظار","تنظیمات برنامه","بازگشت به اچ سویت"};
   String[] kinds={"bookmark","add","history","search",desktop?"phone":"desktop","copy","lock","clipboard","tools","arrow-left"};dialog().setTitle("ابزارهای مرورگر").setAdapter(browserIconRows(opts,kinds),(d,i)->{
     switch(i){case 0->browserCollection(true);case 1->browserBookmark();case 2->browserCollection(false);case 3->showBrowserFind();case 4->secureBrowser.desktop(!desktop);
       case 5->{String url=secureBrowser.url();if(url!=null){((android.content.ClipboardManager)getSystemService(CLIPBOARD_SERVICE)).setPrimaryClip(ClipData.newPlainText("URL",url));state("نشانی کپی شد","فقط در کلیپ‌بورد گوشی قرار گرفت.",false,false);}else state("نشانی موجود نیست","ابتدا صفحه‌ای باز کن.",true,false);}
       case 6->browserPrivacy();case 7->{if(pendingShare==null){state("اشتراک در انتظار نیست","هیچ لینک یا متنی برای ارسال به رایانه نگه نداشته شده است.",false,false);}else if(session!=null&&!busy){shareOffered=false;offerPendingShare();}else dialog().setTitle("اشتراک در انتظار").setMessage("این پیوند یا متن فقط در حافظه گوشی است و هنوز به رایانه ارسال نشده. می‌توانی مرور را ادامه دهی یا آن را پاک کنی.").setNegativeButton("ادامه مرور",null).setNeutralButton("پاک کردن",(x,j)->{pendingShare=null;shareOffered=false;state("اشتراک پاک شد","اطلاعاتی ارسال نشد.",false,false);}).setPositiveButton("اتصال رایانه",(x,j)->connectFromBrowser()).show();}case 8->showLocalSettings();case 9->{if(!busy){if(session!=null)showPage(Page.DASHBOARD);else home();}}}
   }).setNegativeButton("بستن",null).show();
 }
 private void showBrowser(){
   if(busy)return;protectScreen();disposeBrowser();clearDownloadPage();page=Page.BROWSER;palette();actions.clear();transferProgress=null;transferDetails=null;audioState=null;audioToggle=null;
   FrameLayout root=new FrameLayout(this);browserChromeRoot=root;root.setBackgroundColor(background);LinearLayout outer=vertical();browserContent=outer;outer.setLayoutDirection(View.LAYOUT_DIRECTION_RTL);
   outer.setPadding(dp(BrowserToolbar.GUTTER_DP),dp(3),dp(BrowserToolbar.GUTTER_DP),dp(3));root.addView(outer,new FrameLayout.LayoutParams(-1,-1));panel=null;body=null;
   LinearLayout meta=row();browserTitle=label("مرورگر H Suite",12,ink,true);browserTitle.setMaxLines(1);browserTitle.setEllipsize(TextUtils.TruncateAt.END);meta.addView(browserTitle,new LinearLayout.LayoutParams(0,-2,1));
   browserConnection=label("مرور مستقل",10,muted,false);browserConnection.setMaxLines(1);browserConnection.setEllipsize(TextUtils.TruncateAt.END);
   LinearLayout bar=row();bar.setLayoutDirection(View.LAYOUT_DIRECTION_LTR);outer.addView(bar,new LinearLayout.LayoutParams(-1,dp(48)));

   browserAddress=new EditText(this);browserAddress.setSingleLine(true);browserAddress.setTextDirection(View.TEXT_DIRECTION_LTR);browserAddress.setLayoutDirection(View.LAYOUT_DIRECTION_LTR);browserAddress.setTextSize(14);browserAddress.setHint("نشانی یا جست‌وجو");
   browserAddress.setInputType(InputType.TYPE_CLASS_TEXT|InputType.TYPE_TEXT_VARIATION_URI);browserAddress.setImeOptions(android.view.inputmethod.EditorInfo.IME_ACTION_GO);browserAddress.setFilters(new InputFilter[]{new InputFilter.LengthFilter(RemoteLink.MAX_URL)});browserAddress.setSaveEnabled(false);browserAddress.setImportantForAutofill(View.IMPORTANT_FOR_AUTOFILL_NO);browserAddress.setPadding(dp(14),0,dp(14),0);
   styleBrowserInput(browserAddress);browserAddress.setSelectAllOnFocus(true);browserAddress.setContentDescription("نشانی HTTPS یا جست‌وجو");
   bar.addView(browserAddress,new LinearLayout.LayoutParams(0,dp(48),1));ImageButton go=browserIconButton("باز کردن نشانی یا جست‌وجو","arrow-right",true);bar.addView(go,new LinearLayout.LayoutParams(dp(48),dp(48)));actions.add(go);
   browserTabButton=browserIconButton("زبانه‌ها","tabs",false);bar.addView(browserTabButton,new LinearLayout.LayoutParams(dp(48),dp(48)));actions.add(browserTabButton);browserTabButton.setOnClickListener(v->showBrowserTabs());
   ImageButton menu=browserIconButton("ابزارهای مرورگر","browser-more",false);bar.addView(menu,new LinearLayout.LayoutParams(dp(48),dp(48)));actions.add(menu);menu.setOnClickListener(v->browserMenu());
   browserFindRow=vertical();browserFindRow.setVisibility(View.GONE);outer.addView(browserFindRow,new LinearLayout.LayoutParams(-1,-2));LinearLayout findInputRow=row();browserFindRow.addView(findInputRow,new LinearLayout.LayoutParams(-1,-2));LinearLayout findActionsRow=row();browserFindRow.addView(findActionsRow,new LinearLayout.LayoutParams(-1,-2));
   browserFind=new EditText(this);browserFind.setSingleLine(true);browserFind.setTextColor(ink);browserFind.setHintTextColor(muted);browserFind.setHint("جست‌وجوی متن");browserFind.setTextSize(13);browserFind.setFilters(new InputFilter[]{new InputFilter.LengthFilter(256)});browserFind.setSaveEnabled(false);browserFind.setImportantForAutofill(View.IMPORTANT_FOR_AUTOFILL_NO);browserFind.setBackground(rounded(surface,12,stroke));
   styleBrowserInput(browserFind);browserFind.setContentDescription("جست‌وجو در متن صفحه");browserFind.setMinHeight(dp(48));findInputRow.addView(browserFind,new LinearLayout.LayoutParams(0,dp(48),1));browserFindCount=label("۰",12,muted,false);browserFindCount.setGravity(Gravity.CENTER);findInputRow.addView(browserFindCount,new LinearLayout.LayoutParams(dp(72),dp(48)));browserFindCount.setAccessibilityLiveRegion(View.ACCESSIBILITY_LIVE_REGION_POLITE);
   browserButton(findActionsRow,"نتیجه قبلی","arrow-up",false,false,()->{if(secureBrowser!=null)secureBrowser.findNext(false);}).setContentDescription("نتیجهٔ قبلی جست‌وجوی صفحه");browserButton(findActionsRow,"نتیجه بعدی","arrow-down",false,false,()->{if(secureBrowser!=null)secureBrowser.findNext(true);}).setContentDescription("نتیجهٔ بعدی جست‌وجوی صفحه");browserButton(findActionsRow,"بستن","clear",false,false,this::hideBrowserFind).setContentDescription("بستن جست‌وجوی صفحه");
   browserFind.addTextChangedListener(new TextWatcher(){public void beforeTextChanged(CharSequence s,int start,int count,int after){}public void onTextChanged(CharSequence s,int start,int before,int count){SecureBrowserView tab=secureBrowser;if(tab==null)return;if(s.length()==0){tab.clearFind();browserFindCount.setText("۰");}else tab.find(s.toString(),(active,total,done)->{if(tab==secureBrowser&&done)browserFindCount.setText(total==0?"۰":(active+1)+" / "+total);});}public void afterTextChanged(Editable s){}});
   browserProgress=new ProgressBar(this,null,android.R.attr.progressBarStyleHorizontal);browserProgress.setMax(100);browserProgress.setProgressTintList(ColorStateList.valueOf(accent));browserProgress.setVisibility(View.GONE);outer.addView(browserProgress,new LinearLayout.LayoutParams(-1,dp(3)));
   LinearLayout errorRow=row();outer.addView(errorRow,new LinearLayout.LayoutParams(-1,-2));browserError=label("",12,ink,false);errorRow.addView(browserError,new LinearLayout.LayoutParams(0,-2,1));browserError.setAccessibilityLiveRegion(View.ACCESSIBILITY_LIVE_REGION_POLITE);browserError.setVisibility(View.GONE);
   browserRetry=browserIconButton("تلاش دوباره برای بارگذاری صفحه","refresh",false);errorRow.addView(browserRetry,new LinearLayout.LayoutParams(dp(48),dp(48)));browserRetry.setVisibility(View.GONE);actions.add(browserRetry);browserRetry.setOnClickListener(v->{if(!busy&&secureBrowser!=null)secureBrowser.reload();});
   browserWebHost=new FrameLayout(this);outer.addView(browserWebHost,new LinearLayout.LayoutParams(-1,0,1));
   browserLanding=new ScrollView(this);browserLanding.setFillViewport(true);browserStart=vertical();browserStart.setPadding(0,dp(10),0,dp(10));browserLanding.addView(browserStart,new ScrollView.LayoutParams(-1,-2));browserWebHost.addView(browserLanding,new FrameLayout.LayoutParams(-1,-1));
   LinearLayout nav=row();nav.setLayoutDirection(View.LAYOUT_DIRECTION_RTL);outer.addView(nav,new LinearLayout.LayoutParams(-1,dp(BrowserToolbar.TARGET_DP)));
   browserPrev=browserButton(nav,"قبلی","arrow-right",false,true,()->{if(secureBrowser!=null){browserShowingStart=false;secureBrowser.back();renderBrowserTab();}});
   browserNext=browserButton(nav,"بعدی","arrow-left",false,true,()->{if(secureBrowser!=null){browserShowingStart=false;secureBrowser.forward();renderBrowserTab();}});
   browserRefresh=browserButton(nav,"تازه","refresh",false,true,()->{if(secureBrowser!=null){browserShowingStart=false;secureBrowser.reloadOrStop();renderBrowserTab();}});
   browserButton(nav,"خانه","home",false,true,()->{browserShowingStart=true;hideBrowserFind();browserAddress.setText("");renderBrowserStart();renderBrowserTab();});

   browserButton(nav,"دانلود روی رایانه","download",true,false,()->{if(secureBrowser!=null)secureBrowser.requestCurrent(browserShowingStart);});
   browserPcButton=browserButton(nav,"فهرست دانلود","list",false,false,()->{if(browserRemoteReady())showPage(Page.DOWNLOADS);else if(browserDownloadPermissionMissing())browserDownloadPermissionHelp();else connectFromBrowser();});
   LinearLayout statusRow=row();outer.addView(statusRow,new LinearLayout.LayoutParams(-1,-2));statusMark=label("●",14,accent,true);statusRow.addView(statusMark,new LinearLayout.LayoutParams(dp(24),-2));LinearLayout detail=vertical();statusRow.addView(detail,new LinearLayout.LayoutParams(0,-2,1));statusTitle=text(detail,"مرورگر مستقل آماده است",12,ink,true);status=text(detail,"برای باز کردن سایت رایانه لازم نیست؛ فقط اینترنت گوشی کافی است.",11,muted,false);status.setAccessibilityLiveRegion(View.ACCESSIBILITY_LIVE_REGION_POLITE);browserConnection.setTextSize(10);detail.addView(browserConnection,new LinearLayout.LayoutParams(-1,-2));spinner=new ProgressBar(this);spinner.setVisibility(View.GONE);statusRow.addView(spinner,new LinearLayout.LayoutParams(dp(24),dp(24)));

   go.setOnClickListener(v->{if(secureBrowser!=null){browserShowingStart=false;secureBrowser.open();renderBrowserTab();}else state("مرورگر آماده نیست","از دکمه تلاش دوباره در صفحه آغاز استفاده کن.",true,false);});
   browserAddress.setOnEditorActionListener((v,a,event)->{if(a==android.view.inputmethod.EditorInfo.IME_ACTION_GO){go.performClick();return true;}return false;});
   if(Build.VERSION.SDK_INT>=30)root.setOnApplyWindowInsetsListener((v,insets)->{android.graphics.Insets a=insets.getInsets(WindowInsets.Type.systemBars()|WindowInsets.Type.displayCutout());android.graphics.Insets ime=insets.getInsets(WindowInsets.Type.ime());root.setPadding(a.left,a.top,a.right,Math.max(a.bottom,ime.bottom));return insets;});else root.setFitsSystemWindows(true);
   setContentView(root);root.requestApplyInsets();styleBrowserBars(root);newBrowserTab();renderBrowserStart();allowBrowserScreenshot();
 }

 private void manualDownload(){
   LinearLayout form=vertical();form.setPadding(dp(16),dp(8),dp(16),dp(8));EditText link=input(form,"https://example.org/file.zip",2,true);
   link.setFilters(new InputFilter[]{new InputFilter.LengthFilter(RemoteLink.MAX_URL)});
   AlertDialog d=dialog().setTitle("افزودن لینک مستقیم").setView(form).setNegativeButton("لغو",null).setPositiveButton("بررسی",null).create();
   d.setOnShowListener(v->d.getButton(AlertDialog.BUTTON_POSITIVE).setOnClickListener(w->{try{String url=RemoteLink.direct(link.getText().toString().trim());d.dismiss();confirmEnqueue(url,false);}catch(IllegalArgumentException e){link.setError("فقط پیوند عمومی مستقیم HTTP(S) بدون پارامتر یا توکن");}}));d.show();
 }
 private void showUnavailableDownload(DownloadOffer.Unavailable reason){
   if(isFinishing()||isDestroyed()||unavailableDownloadDialog!=null&&unavailableDownloadDialog.isShowing())return;
   String detail=switch(reason){
     case NO_LINK->"هنوز پیوندی برای دانلود انتخاب نشده است.";
     case PLAYBACK_PAGE->"نشانی انتخاب‌شده صفحهٔ پخش است، نه یک پیوند مستقیم فایل.";
     case NOT_PUBLIC_DIRECT->"پیوند مستقیم و عمومی این فایل تأیید نشد؛ نمی‌توان آن را به رایانه واگذار کرد.";
   };
   AlertDialog d=dialog().setTitle("دانلود فایل")
       .setMessage(detail+"\n\nاگر سایت لینک مستقیم دانلود دارد، همان لینک را انتخاب کن یا روی آن نگه دار. پیوند خصوصی یا وابسته به نشست ارسال نمی‌شود.\nهیچ دانلودی شروع نشده است.")
       .setNegativeButton("لغو",null).setPositiveButton("شروع دانلود",null).create();
   unavailableDownloadDialog=d;
   d.setOnDismissListener(v->{if(unavailableDownloadDialog==d)unavailableDownloadDialog=null;});
   d.setOnShowListener(v->d.getButton(AlertDialog.BUTTON_POSITIVE).setEnabled(false));
   d.show();
 }
 private void confirmEnqueue(String url,boolean fromShare){
   if(RemoteLink.playbackPage(url)){state("این نشانی صفحهٔ پخش است","در مرورگر، گزینهٔ دانلود رسمی سایت و کیفیت موردنظر را انتخاب کن، نه دکمهٔ واگذاری صفحه.",true,false);return;}
   final String validated;try{validated=RemoteLink.direct(url);}catch(IllegalArgumentException e){state("لینک نامعتبر","پیوند باید عمومی، مستقیم و بدون بخش پارامتر یا توکن باشد.",true,false);return;}
   if(browserDownloadPermissionMissing()){browserDownloadPermissionHelp();return;}
   if(!browserRemoteReady()){
     dialog().setTitle("دانلود روی رایانه نیازمند اتصال است").setMessage("این پیوند را تا اتصال بعدی نگه دارم؟ هنوز هیچ درخواستی ارسال نشده است.").setNegativeButton("لغو",null).setPositiveButton("نگه‌داشتن لینک",(d,w)->{pendingShare=validated;shareOffered=false;if(page!=Page.BROWSER)home();state("لینک در انتظار ارسال","در گوشی نگه داشته شد؛ برای دانلود رایانه بعداً متصل شو. مرور می‌تواند ادامه یابد.",false,false);}).show();return;
   }
   final Session current=session;final int requestEpoch=epoch;final String sharedAtSend=pendingShare;
   dialog().setTitle("دانلود فایل روی رایانه؟").setMessage(validated+"\n\nمقصد: مدیر دانلود رایانهٔ "+current.pairing.ip+"\nفقط لینک عمومی ارسال می‌شود. "+(current.canPhoneManageDownloads()?"تأیید شما در این گوشی کافی است.":"تأیید نهایی در رایانه لازم است.")+"")
       .setNegativeButton("لغو",null).setPositiveButton("شروع دانلود",(d,w)->run("واگذاری دانلود",current.canPhoneManageDownloads()?"در حال ارسال درخواست…":"منتظر تأیید رایانه…",false,()->{
          try{current.enqueueDownload(validated);}catch(ConnectionFailure.Refused refused){
             if(refused.status==409||refused.status==503){ui(()->{if(epoch==requestEpoch&&session==current)state("مدیر دانلود آماده نیست","در رایانه H Studio و DownloadManagerH را باز کنید؛ اتصال را بررسی کنید، ابتدا فهرست دانلودها را تازه‌سازی کنید و سپس در صورت ثبت نشدن، دوباره شروع را بزنید.",true,false);});return;}
             if(refused.status==422||refused.status==502){ui(()->{if(epoch==requestEpoch&&session==current)state("فایل در دسترس نیست",refused.status==422?"سرور فایل مستقیم عمومی ارائه نکرد. در سایت دوباره گزینهٔ دانلود رسمی را انتخاب کن.":"رایانه نتوانست به سرور فایل برسد. اتصال اینترنت رایانه و فعال بودن لینک را بررسی کن.",true,false);});return;}throw refused;
          }
          ui(()->{if(epoch==requestEpoch&&session==current){if(fromShare&&java.util.Objects.equals(pendingShare,sharedAtSend)){pendingShare=null;shareOffered=false;}state("لینک به مدیر دانلود رسید","دانلود و صف آن روی رایانه مدیریت می‌شود.",false,false);if(page==Page.DOWNLOADS)showPage(Page.DOWNLOADS);}});
       })).show();
 }
 private void sendClipboard(String value,boolean fromShare){
   if(session==null||!session.canClipboard()||!RemoteLink.validSharedText(value))return;
   Session current=session;int id=epoch;run("ارسال متن",current.canPhoneManageClipboard()?"ارسال متن درخواستی…":"منتظر تأیید رایانه…",false,()->{
     current.post("/clip/write",value);ui(()->{if(epoch==id&&current==session){if(fromShare&&java.util.Objects.equals(pendingShare,value)){pendingShare=null;shareOffered=false;}state("متن ارسال شد","کلیپ‌بورد رایانه به‌روزرسانی شد.",false,false);}});
   });
 }
 private void downloadOptions(RemoteDownloadItem item){
   if(busy)return;
   ArrayList<String> choices=new ArrayList<>();ArrayList<Runnable> callbacks=new ArrayList<>();
   if(item.canPause()){choices.add("توقف موقت دانلود");callbacks.add(()->controlManaged(item,true));}
   if(item.canResume()){choices.add("ادامه دانلود");callbacks.add(()->controlManaged(item,false));}
   if(item.canStream()){choices.add(item.isVideo()?"پخش فیلم از رایانه":"پخش صوت از رایانه");callbacks.add(()->streamManaged(item));}
   if(item.canReceive()){choices.add("دانلود و ذخیره در گوشی");callbacks.add(()->fetchManaged(item));}
   if(item.canRename()){choices.add("تغییر نام فایل");callbacks.add(()->renameManaged(item));}
   if(item.canRemove()){choices.add("فقط حذف از فهرست");callbacks.add(()->removeManaged(item,false));}
   if(item.canDelete()){choices.add("حذف فایل از رایانه (سطل بازیافت)");callbacks.add(()->removeManaged(item,true));}
   if(choices.isEmpty()){state("گزینه‌ای فعال نیست","پس از تکمیل دانلود یا فعال شدن دسترسی، دوباره فهرست را تازه کن.",false,false);return;}
   actionDialogOpen=true;AlertDialog options=dialog().setTitle(item.name).setItems(choices.toArray(new String[0]),(d,i)->callbacks.get(i).run()).setNegativeButton("بستن",null).create();options.setOnDismissListener(d->actionDialogOpen=false);options.show();
 }
 private String approvalLabel(Session current){return current.canPhoneManageDownloads()?"حالت کنترل کامل: تأیید صریح شما در همین گوشی کافی است.":"حالت جداگانه: تأیید رایانه نیز لازم است.";}
 private String approvalProgress(Session current){return current.canPhoneManageDownloads()?"در حال ارسال درخواست تأییدشده گوشی…":"منتظر تأیید رایانه…";}
 private void controlManaged(RemoteDownloadItem item,boolean pause){
   if(session==null||!session.canManageDownloads()||(pause?!item.canPause():!item.canResume()))return;
   Session current=session;int id=epoch;
   String action=pause?"توقف موقت دانلود":"ادامه دانلود";
   dialog().setTitle(action).setMessage(item.name+"\n\n"+approvalLabel(current))
       .setNegativeButton("لغو",null).setPositiveButton(action,(d,w)->run(action,approvalProgress(current),false,()->{
         current.controlManaged(item,pause);ui(()->{if(epoch==id&&session==current&&page==Page.DOWNLOADS)showPage(Page.DOWNLOADS);});
       })).show();
 }
 private void renameManaged(RemoteDownloadItem item){
   if(session==null||!session.canManageDownloads()||!item.canRename()||busy)return;
   Session current=session;int id=epoch;String extension=RenameName.extension(item.name);
   LinearLayout form=vertical();form.setPadding(dp(16),dp(8),dp(16),dp(8));
   text(form,"نام فعلی: "+item.name+"\nپسوند بدون تغییر: "+(extension.isEmpty()?"بدون پسوند":extension),13,muted,false);
   text(form,approvalLabel(current),13,muted,false);
   EditText name=input(form,"نام جدید فایل (بدون پسوند)",1,true);
   name.setFilters(new InputFilter[]{new InputFilter.LengthFilter(Math.max(1,160-extension.length()))});
   name.setText(RenameName.stem(item.name));name.selectAll();
   AlertDialog d=dialog().setTitle("تغییر نام فایل رایانه").setView(form)
       .setNegativeButton("لغو",null).setPositiveButton("تغییر نام",null).create();
   d.setOnShowListener(v->d.getButton(AlertDialog.BUTTON_POSITIVE).setOnClickListener(w->{
     String next=name.getText().toString()+extension;
     if(!RenameName.valid(item.name,next)||item.name.equalsIgnoreCase(next)){name.setError("نام جدید معتبر و متفاوت وارد کن.");return;}
     d.dismiss();run("تغییر نام فایل",approvalProgress(current),false,()->{
       try{current.renameManaged(item,next);}
       catch(ConnectionFailure.Refused denied){
         String message=switch(denied.status){
           case 403->"تأیید رایانه دریافت نشد.";
           case 404,412->"ردیف یا فایل تغییر کرده است؛ فهرست را تازه‌سازی کن.";
           case 409->"نام فایل تکراری است یا عملیات دیگری در جریان است.";
           case 422->"تغییر نام تأیید نشد. وضعیت فایل و فهرست رایانه را بررسی کن.";
           default->"رایانه یا مدیر دانلود آماده نیست، فهرست را تازه‌سازی کن.";
         };ui(()->{if(epoch==id&&session==current)state("تغییر نام انجام نشد",message,true,false);});return;
       }
       ui(()->{if(epoch==id&&session==current&&page==Page.DOWNLOADS)showPage(Page.DOWNLOADS);});
     });
   }));d.show();
 }
 private void removeManaged(RemoteDownloadItem item,boolean delete){
   if(session==null||!session.canManageDownloads())return;Session current=session;int id=epoch;
   dialog().setTitle(delete?"انتقال فایل به سطل بازیافت رایانه؟":"حذف فقط از فهرست؟")
       .setMessage(item.name+"\n\n"+(delete?"فقط فایل مرتبط با همین دانلود به سطل بازیافت رایانه می‌رود؛ ردیف فهرست باقی می‌ماند.":"فقط ردیف دانلود حذف می‌شود؛ فایل روی رایانه باقی می‌ماند.")+"\n"+approvalLabel(current))
       .setNegativeButton("لغو",null).setPositiveButton(delete?"حذف فایل":"حذف ردیف",(d,w)->run("درخواست حذف",approvalProgress(current),false,()->{
         try{current.removeManaged(item,delete);}
           catch(ConnectionFailure.Refused refused){
             String detail=switch(refused.status){
               case 403->"تأیید دریافت نشد یا دسترسی نشست مورد اعتماد پایان یافته است.";
               case 404,412->"این ردیف یا مشخصات فایل تغییر کرده است؛ فهرست را تازه‌سازی کن.";
               case 423->"دانلود یا عملیات دیگری در حال اجراست؛ کمی صبر کن و فهرست را تازه‌سازی کن.";
               case 422->"انتقال فایل به سطل بازیافت تأیید نشد. وضعیت فایل و سطل بازیافت رایانه را بررسی کن؛ حذف دائمی اجرا نمی‌شود.";
               case 503->"مدیر دانلود آماده نیست. در رایانه DownloadManagerH و H Studio را باز کن و دوباره فهرست را تازه‌سازی کن.";
               default->"عملیات تأیید نشد؛ بررسی کن مدیر دانلود روی رایانه باز باشد و فهرست را تازه‌سازی کن.";
             };
             ui(()->{if(epoch==id&&session==current)state("درخواست حذف انجام نشد",detail,true,false);});return;
           }
           ui(()->{if(epoch==id&&session==current&&page==Page.DOWNLOADS)showPage(Page.DOWNLOADS);});
       })).show();
 }
 private void streamManaged(RemoteDownloadItem item){
   if(session==null||!session.canManageDownloads()||!item.canStream())return;final Session current=session;final int id=epoch;
   run("درخواست پخش امن",current.canPhoneManageDownloads()?"در حال ارسال درخواست…":"منتظر تأیید رایانه…",false,()->{
     ManagedStreamLease lease=current.approveStream(item);ui(()->{if(epoch!=id||session!=current)return;
       if(lease.video){stopAudio("");if(managedVideo!=null)managedVideo.close();managedVideo=new ManagedVideoDialog(this,current,lease);}
       else {if(managedVideo!=null){managedVideo.close();managedVideo=null;}
         PlaybackService.startDownload(this,current,connectedInfo,lease,playbackObserver);if(page==Page.DOWNLOADS)showPage(Page.DOWNLOADS);}
     });
   });
 }

 private void buildPlayer(LinearLayout stream,JSONObject info,boolean expanded){
       int tracks=PlaybackService.trackCount(info);
       audioInfo=info;
       LinearLayout playerTop=row();stream.addView(playerTop,new LinearLayout.LayoutParams(-1,-2));
       if(!compatibility){ImageView art=new ImageView(this);art.setImageDrawable(new SuiteIcon("music",accent));art.setImportantForAccessibility(View.IMPORTANT_FOR_ACCESSIBILITY_NO);
         art.setPadding(dp(12),dp(12),dp(12),dp(12));art.setBackground(glass(raised,15,stroke));playerTop.addView(art,new LinearLayout.LayoutParams(dp(expanded?64:48),dp(expanded?64:48)));}
       LinearLayout metadata=vertical();LinearLayout.LayoutParams metaParams=new LinearLayout.LayoutParams(0,-2,1);metaParams.setMarginStart(dp(9));playerTop.addView(metadata,metaParams);
       text(metadata,"پخش امن موسیقی",12,accent,true);
       audioTitle=text(metadata,PlaybackService.titleAt(info,tracks>0?0:-1),expanded?17:14,ink,true);
       audioState=text(metadata,"پخش در پس‌زمینه و صفحهٔ قفل؛ فقط تا پایان نشست امن.",13,muted,false);
       audioToggle=audioButton(stream,"پخش روی گوشی","play",true,this::toggleAudio);
       if(expanded)audioButton(stream,"قطع پخش گوشی","stop",false,()->stopAudio("پخش گوشی متوقف شد."));
       PlaybackService.attach(session,playbackObserver);
       if(expanded&&tracks>0){
         LinearLayout playlist=card(body,surface);
         text(playlist,"فهرست پخش رایانه",17,ink,true);
         ArrayList<View> rows=new ArrayList<>();
         ArrayList<String> names=new ArrayList<>();
         search(playlist,"جست‌وجوی آهنگ",rows,names);
         for(int index=0;index<tracks;index++){
           int selected=index;
           String name=PlaybackService.titleAt(info,index);
           rows.add(iconButton(playlist,name,"play",false,
               ()->PlaybackService.start(this,session,info,selected,playbackObserver)));
           names.add(name);
         }
       }
       if(expanded)text(stream,"پخش گوشی در پس‌زمینه ادامه دارد و با قطع اتصال پایان می‌یابد.",12,muted,false);
 }

 private void clearDownloadPage(){
   connectionHandler.removeCallbacks(autoDownloads);downloadListHost=null;downloadSearch=null;lastDownloadSnapshot=null;
 }
 private void scheduleDownloads(){
   connectionHandler.removeCallbacks(autoDownloads);
   if(visible&&page==Page.DOWNLOADS&&session!=null&&session.canReadDownloads()&&downloadListHost!=null)
     connectionHandler.postDelayed(autoDownloads,5000);
 }
 private ArrayList<RemoteDownloadItem> parseDownloads(Session current,String raw)throws Exception{
   JSONArray arr=new JSONArray(raw);
   if(arr.length()>(current.canManageDownloads()?RemoteDownloadItem.MAX_CENTER_ROWS:RemoteDownloadItem.MAX_ROWS))throw new IOException("Oversized download list");
   ArrayList<RemoteDownloadItem> items=new ArrayList<>();java.util.HashSet<Integer> ids=new java.util.HashSet<>();
   for(int i=0;i<arr.length();i++){
     JSONObject o=arr.getJSONObject(i);
     RemoteDownloadItem item=current.canManageDownloads()?new RemoteDownloadItem(o.get("id"),o.get("name"),o.get("size"),o.get("state"),o.get("received"),true,Boolean.TRUE.equals(o.opt("canReceive")),Boolean.TRUE.equals(o.opt("canStream")),Boolean.TRUE.equals(o.opt("canRemove")),Boolean.TRUE.equals(o.opt("canDelete")),Boolean.TRUE.equals(o.opt("canPause")),Boolean.TRUE.equals(o.opt("canResume")),Boolean.TRUE.equals(o.opt("canRename"))):new RemoteDownloadItem(o.get("id"),o.get("name"),o.get("size"),o.get("state"));
     if(!ids.add(item.id))throw new IOException("Duplicate id");items.add(item);
   }
   return items;
 }
 private void refreshDownloads(LinearLayout host){
   final Session current=session;final int requestEpoch=epoch;
   if(current==null||!current.canReadDownloads())return;
   run("دریافت فهرست دانلود","در حال خواندن فهرست مجاز رایانه…",false,()->{
     String raw=current.listDownloads();ArrayList<RemoteDownloadItem> items=parseDownloads(current,raw);
     ui(()->{if(epoch!=requestEpoch||session!=current||downloadListHost!=host)return;lastDownloadSnapshot=raw;renderDownloads(host,items);});
   });
 }
 private void refreshDownloadsQuietly(){
   final Session current=session;final int id=epoch;final LinearLayout host=downloadListHost;
   if(!visible||page!=Page.DOWNLOADS||current==null||!current.canReadDownloads()||host==null)return;
   // No background polling, overlapping jobs, or interruption of an active search/choice.
   if(busy||autoListInFlight||!hasWindowFocus()||(downloadSearch!=null&&downloadSearch.hasFocus())||actionDialogOpen){scheduleDownloads();return;}
   autoListInFlight=true;
   worker.execute(()->{
     try{
       String raw=current.listDownloads();ArrayList<RemoteDownloadItem> rows=parseDownloads(current,raw);
       ui(()->{if(visible&&epoch==id&&session==current&&downloadListHost==host&&!busy&&hasWindowFocus()&&!actionDialogOpen&&(downloadSearch==null||!downloadSearch.hasFocus())&&!raw.equals(lastDownloadSnapshot)){lastDownloadSnapshot=raw;renderDownloads(host,rows);}});
     }catch(Exception ignored){/* Keep existing results; manual refresh gives a clear error. */}
     finally{ui(()->{autoListInFlight=false;scheduleDownloads();});}
   });
 }
 private static boolean inside(View view,View parent){
   for(android.view.ViewParent p=view.getParent();p!=null;p=p.getParent())if(p==parent)return true;
   return false;
 }
 private void renderDownloads(LinearLayout host,ArrayList<RemoteDownloadItem> items){
   String filter=downloadSearch==null?"":downloadSearch.getText().toString();int scrollY=pendingScroll==null?0:pendingScroll.getScrollY();downloadSearch=null;
   actions.removeIf(v->inside(v,host));host.removeAllViews();
   if(items.isEmpty()){text(host,"در این نشست دانلود مجازی برای نمایش وجود ندارد.",13,muted,false);return;}
   text(host,java.text.NumberFormat.getIntegerInstance(java.util.Locale.forLanguageTag("fa-IR")).format(items.size())+" مورد در فهرست",13,accent,true);
   ArrayList<View> rows=new ArrayList<>();ArrayList<String> keys=new ArrayList<>();
   downloadSearch=search(host,"جست‌وجوی نام دانلود",rows,keys);
   LinearLayout list=vertical();host.addView(list,new LinearLayout.LayoutParams(-1,-2));
   for(RemoteDownloadItem item:items){
     LinearLayout r=card(list,raised);
     LinearLayout itemRow=row();r.addView(itemRow,new LinearLayout.LayoutParams(-1,-2));if(!compatibility){ImageView fileGlyph=new ImageView(this);fileGlyph.setImageDrawable(new SuiteIcon(item.isVideo()?"video":item.isAudio()?"music":"file",accent));fileGlyph.setPadding(dp(8),dp(8),dp(8),dp(8));fileGlyph.setBackground(rounded(background,12,stroke));fileGlyph.setImportantForAccessibility(View.IMPORTANT_FOR_ACCESSIBILITY_NO);itemRow.addView(fileGlyph,new LinearLayout.LayoutParams(dp(38),dp(38)));}LinearLayout itemText=vertical();LinearLayout.LayoutParams itemLp=new LinearLayout.LayoutParams(0,-2,1);itemLp.setMarginStart(dp(10));itemRow.addView(itemText,itemLp);
     TextView name=text(itemText,item.name,14,ink,true);name.setTextDirection(View.TEXT_DIRECTION_FIRST_STRONG);
     text(itemText,item.sizeLabel()+"  •  "+item.stateLabel(),12,muted,false);
     if(item.center&&!item.state.equals("completed")&&!item.state.equals("missing")){
       gap(r,6);ProgressBar progress=new ProgressBar(this,null,android.R.attr.progressBarStyleHorizontal);
       progress.setProgressTintList(ColorStateList.valueOf(accent));progress.setMax(100);progress.setIndeterminate(item.progress()<0&&item.state.equals("downloading"));
       if(item.progress()>=0)progress.setProgress(item.progress());
       r.addView(progress,new LinearLayout.LayoutParams(-1,dp(8)));text(r,item.receivedLabel()+" دریافت شده",12,muted,false);
     }
     if(item.canPause())iconButton(r,"توقف موقت دانلود","pause",false,()->controlManaged(item,true));
     if(item.canResume())iconButton(r,"ادامه دانلود","play",false,()->controlManaged(item,false));
     if(item.center&&(item.canReceive()||item.canStream()||item.canRemove()||item.canDelete()||item.canRename())){
       ImageView more=new ImageView(this);more.setImageDrawable(new SuiteIcon("more",accent));more.setImportantForAccessibility(View.IMPORTANT_FOR_ACCESSIBILITY_NO);more.setPadding(dp(8),dp(8),dp(8),dp(8));itemRow.addView(more,new LinearLayout.LayoutParams(dp(42),dp(42)));
       text(r,"گزینه‌های فایل",12,accent,true);
       r.setMinimumHeight(dp(64));r.setFocusable(true);r.setContentDescription(item.name+"، "+item.sizeLabel()+"، "+item.stateLabel()+"، باز کردن گزینه‌ها");
       itemRow.setImportantForAccessibility(View.IMPORTANT_FOR_ACCESSIBILITY_NO_HIDE_DESCENDANTS);
       if(!compatibility)r.setBackground(focusSurface(raised,18,false));
       actions.add(r);r.setOnClickListener(v->{if(!busy)downloadOptions(item);});
     }else if(item.canReceive())iconButton(r,"دریافت و ذخیره در گوشی","receive",false,()->fetchManaged(item));
     rows.add(r);keys.add(item.name);
   }
   if(downloadSearch!=null&&!filter.isEmpty())downloadSearch.setText(filter);
   if(pendingScroll!=null){ScrollView sc=pendingScroll;sc.post(()->{if(page==Page.DOWNLOADS&&pendingScroll==sc)sc.scrollTo(0,scrollY);});}
   setBusy(busy);
 }
 private void openDocument(Intent intent,int request){
   if(!documents.begin(request,epoch)){state("عملیات دیگری در حال انجام است","ابتدا انتخاب فایل قبلی را کامل کنید.",true,false);return;}
   setBusy(true);
   try{startActivityForResult(intent,request);}
   catch(RuntimeException e){documents.reset();setBusy(false);if(request==SAVE)discard();state("انتخاب فایل ممکن نیست","مدیر فایل سیستم را بررسی کنید.",true,false);}
 }
 private void toggleAudio(){
   if(session==null||session.isClosed()||audioState==null||audioInfo==null)return;
   if(PlaybackService.owns(session)){PlaybackService.toggle(session);return;}
   if(!audioInfo.optBoolean("audio",false))return;
   PlaybackService.start(this,session,audioInfo,PlaybackService.trackCount(audioInfo)>0?0:-1,playbackObserver);
 }
 private void renderAudioState(String state){
   PlaybackService.Request playing=PlaybackService.current();
   if(audioTitle!=null&&playing!=null&&playing.session==session)audioTitle.setText(playing.title);
   if(isDestroyed()||audioState==null||audioToggle==null)return;
   String message=switch(state){
     case "preparing"->"در حال آماده‌سازی پخش امن...";
     case "playing"->"در حال پخش روی گوشی؛ حتی در پس‌زمینه";
     case "paused"->"پخش موقتاً متوقف است";
     case "finished"->"پخش به پایان رسید.";
     case "expired"->"نشست امن پایان یافت؛ دوباره متصل شو.";
     case "error"->"پخش ممکن نشد. ارتباط یا فایل انتخاب‌شده را بررسی کن.";
     default->"پخش گوشی متوقف شد.";
   };
   audioState.setText(message);
   audioToggle.setText("playing".equals(state)?"مکث پخش گوشی":"paused".equals(state)?"ادامهٔ پخش گوشی":"پخش روی گوشی");
   icon(audioToggle,"playing".equals(state)?"pause":"play",true);
   boolean available=PlaybackService.owns(session)||audioInfo!=null&&audioInfo.optBoolean("audio",false);
   audioToggle.setEnabled(available&&!"preparing".equals(state));
   if(!available)audioToggle.setText("برای پخش، فایل را دوباره از دانلودها انتخاب کن");
 }
 private void stopAudio(String message){
   PlaybackService.stop(session);
   if(audioState!=null)audioState.setText(message);
   if(audioToggle!=null){audioToggle.setText("پخش روی گوشی");icon(audioToggle,"play",true);audioToggle.setEnabled(audioInfo!=null&&audioInfo.optBoolean("audio",false));}
 }
 // API 26–32 dispatch Back here. API 33+ registers navigateBack with the platform dispatcher.
 @android.annotation.SuppressLint("GestureBackNavigation")
 @Override public void onBackPressed(){navigateBack();}
 private void navigateBack(){
   if(connectionStep&&session==null){home();return;}
   if(page==Page.BROWSER){if(browserTabsOverview!=null){hideBrowserTabs();return;}if(browserFindRow!=null&&browserFindRow.getVisibility()==View.VISIBLE){hideBrowserFind();return;}if(secureBrowser!=null&&secureBrowser.back()){browserShowingStart=false;renderBrowserTab();return;}if(busy)return;if(session!=null)showPage(Page.DASHBOARD);else home();return;}
   if(busy){if(session==null)home();return;}
   switch(SessionHealth.back(session!=null,page==Page.DASHBOARD,PlaybackService.owns(session))){
     case DASHBOARD -> showPage(Page.DASHBOARD);
     case BACKGROUND -> moveTaskToBack(true);
     case FINISH -> finish();
   }
 }
 private void control(int id,String label){run(label,"در حال ارسال فرمان محدود به H Suite…",false,()->session.post("/control/"+id,""));}
 private void fetchManaged(RemoteDownloadItem item){
   if(item.canReceive())fetch(item.id,item.name,false,item);
 }
 private void fetch(int id,String name,boolean preview){fetch(id,name,preview,null);}
 private Session.Progress progressFor(String name,int requestEpoch){
   return (done,total)->ui(()->{if(epoch!=requestEpoch||transferProgress==null||transferDetails==null)return;
     transferProgress.setIndeterminate(total<=0);
     if(total>0)transferProgress.setProgress((int)Math.min(100,100L*done/total));
     transferDetails.setText(name+"  •  "+done+(total>0?" / "+total:"")+" بایت"+(total>0?"  •  "+Math.min(100,100L*done/total)+"٪":""));
   });
 }
 private boolean autoSave(File file,String name,Session current,int requestEpoch){
   if(Build.VERSION.SDK_INT<29||current.isClosed()||epoch!=requestEpoch)return false;
   Uri destination=null;boolean completed=false;
   try{
     ContentValues cv=new ContentValues();
     cv.put(android.provider.MediaStore.MediaColumns.DISPLAY_NAME,RemoteDownloadItem.safeName(name,"received.bin"));
     String ext=android.webkit.MimeTypeMap.getFileExtensionFromUrl(name);String mime=android.webkit.MimeTypeMap.getSingleton().getMimeTypeFromExtension(ext.toLowerCase(java.util.Locale.ROOT));
     cv.put(android.provider.MediaStore.MediaColumns.MIME_TYPE,mime==null?"application/octet-stream":mime);
     cv.put(android.provider.MediaStore.MediaColumns.RELATIVE_PATH,Environment.DIRECTORY_DOWNLOADS+"/H Suite");
     cv.put(android.provider.MediaStore.MediaColumns.IS_PENDING,1);
     destination=getContentResolver().insert(android.provider.MediaStore.Downloads.EXTERNAL_CONTENT_URI,cv);
     if(destination==null)throw new IOException("Unable to create destination");
     try(InputStream in=new FileInputStream(file);OutputStream out=getContentResolver().openOutputStream(destination,"w")){
       if(out==null)throw new IOException("Unable to open destination");
       Session.copy(in,out,file.length(),true);
     }
     if(current.isClosed()||epoch!=requestEpoch)throw new IOException("Session changed");
     ContentValues finish=new ContentValues();finish.put(android.provider.MediaStore.MediaColumns.IS_PENDING,0);
     if(getContentResolver().update(destination,finish,null,null)!=1)throw new IOException("Unable to finalize destination");
     completed=true;return true;
   }catch(IOException|RuntimeException e){return false;}
   finally{if(!completed&&destination!=null){try{getContentResolver().delete(destination,null,null);}catch(RuntimeException ignored){}}}
 }
 private Intent saveIntent(String name){
   Intent intent=new Intent(Intent.ACTION_CREATE_DOCUMENT);intent.setType("application/octet-stream");intent.addCategory(Intent.CATEGORY_OPENABLE);
   intent.putExtra(Intent.EXTRA_TITLE,RemoteDownloadItem.safeName(name,"فایل دریافتی"));
   if(Build.VERSION.SDK_INT>=26)intent.putExtra(android.provider.DocumentsContract.EXTRA_INITIAL_URI,android.provider.DocumentsContract.buildRootUri("com.android.providers.downloads.documents","downloads"));
   return intent;
 }
 private void fetch(int id,String name,boolean preview,RemoteDownloadItem managed){
   final Session current=session;final int requestEpoch=epoch;run(preview?"دریافت تصویر":"دریافت فایل","در حال انتقال منتخب شما…",false,()->{
     File f=File.createTempFile("transfer-",".tmp",getCacheDir());boolean ok=false;try(FileOutputStream out=new FileOutputStream(f)){if(managed==null)current.download(id,out,progressFor(name,requestEpoch));else current.downloadManaged(managed,out,progressFor(name,requestEpoch));ok=true;}finally{if(!ok)f.delete();}
     if(!preview&&!getPreferences(MODE_PRIVATE).getBoolean("askReceiveName",true)&&autoSave(f,name,current,requestEpoch)){
       f.delete();ui(()->{if(epoch==requestEpoch)state("فایل ذخیره شد","پوشهٔ Downloads / H Suite",false,false);});return;
     }
     runOnUiThread(()->{if(isDestroyed()||isFinishing()||epoch!=requestEpoch){f.delete();return;}discard();cached=f;
       if(preview){BitmapFactory.Options bounds=new BitmapFactory.Options();bounds.inJustDecodeBounds=true;BitmapFactory.decodeFile(f.getPath(),bounds);if(bounds.outWidth<=0||bounds.outHeight<=0){state("تصویر قابل نمایش نیست","فایل را در رایانه بررسی کنید.",true,false);discard();return;}
         BitmapFactory.Options opt=new BitmapFactory.Options();opt.inSampleSize=Math.max(1,Math.max(bounds.outWidth,bounds.outHeight)/1024+1);Bitmap bmp=BitmapFactory.decodeFile(f.getPath(),opt);if(bmp==null){state("تصویر قابل نمایش نیست","فایل را در رایانه بررسی کنید.",true,false);discard();return;}ImageView img=new ImageView(this);img.setAdjustViewBounds(true);img.setImageBitmap(bmp);img.setContentDescription(name);dialog().setTitle(name).setView(img).setPositiveButton("بستن",(d,w)->discard()).setOnDismissListener(d->discard()).show();
       }else{openDocument(saveIntent(name),SAVE);}
     });
   });
 }
 @Override protected void onActivityResult(int request,int result,Intent data){super.onActivityResult(request,result,data);if(request==QR_SCAN){String expectedHost=scanHost;scanHost=null;if(result==RESULT_OK&&data!=null){String raw=data.getStringExtra(QrScanActivity.EXTRA_RESULT);try{Pairing parsed=Pairing.parse(raw);
     if(expectedHost!=null&&!expectedHost.equals(parsed.ip)){
       state("رایانه متفاوت است","کد QR همان رایانهٔ انتخاب‌شده را اسکن کن.",true,false);return;
     }
     qr.setText(raw);startPair();}catch(Exception ex){state("QR نامعتبر","فقط کد جفت‌سازی H Suite پذیرفته می‌شود.",true,false);}}return;}if(request!=UPLOAD&&request!=SAVE)return;if(!documents.finish(request,epoch))return;setBusy(false);if(result!=RESULT_OK||data==null||data.getData()==null){if(request==SAVE)discard();state("لغو شد","فایل ذخیره یا ارسال نشد.",false,false);return;}if(session==null||session.isClosed()){discard();return;}Uri uri=data.getData();final Session current=session;final int requestEpoch=epoch;
   if(request==UPLOAD&&current.canUpload()){dialog().setTitle("ارسال فایل منتخب؟").setMessage(current.canTrustedFiles()?"فقط همین فایل در صندوق ورودی اختصاصی رایانه ذخیره می‌شود؛ فایل موجود جایگزین نمی‌شود.":"فقط همین فایل پس از تأیید رایانه ارسال می‌شود.").setNegativeButton("لغو",null).setPositiveButton("ارسال",(d,w)->run("ارسال فایل",current.canTrustedFiles()?"ارسال به صندوق ورودی…":"منتظر تأیید رایانه و انتقال فایل…",false,()->{long size=-1;String name="received.bin";try(Cursor q=getContentResolver().query(uri,new String[]{OpenableColumns.SIZE,OpenableColumns.DISPLAY_NAME},null,null,null)){if(q!=null&&q.moveToFirst()){if(!q.isNull(0))size=q.getLong(0);if(!q.isNull(1))name=RemoteDownloadItem.safeName(q.getString(1),"received.bin");}}if(size<=0||size>Session.LIMIT)throw new IOException("Invalid size");try(InputStream in=getContentResolver().openInputStream(uri)){if(in==null)throw new IOException();current.upload(in,size,name,progressFor(name,requestEpoch));}})).show();
   }else if(request==SAVE&&cached!=null){File f=cached;run("ذخیره فایل","در حال نوشتن در محل انتخاب‌شده…",false,()->{try(InputStream in=new FileInputStream(f);OutputStream out=getContentResolver().openOutputStream(uri,"w")){if(out==null)throw new IOException();Session.copy(in,out,f.length(),true,progressFor("ذخیره در گوشی",requestEpoch),f.length());}finally{ui(this::discard);}});}}
 private void discard(){if(cached!=null){cached.delete();cached=null;}}
 private interface Job{void run()throws Exception;}
 private void ui(Runnable r){runOnUiThread(()->{if(!isDestroyed()&&!isFinishing())r.run();});}
 private void run(String title,String description,boolean pairing,Job job){if(busy)return;if(transferProgress!=null){transferProgress.setIndeterminate(false);transferProgress.setProgress(0);if(transferDetails!=null)transferDetails.setText("آمادهٔ انتقال");}setBusy(true);int id=epoch;state(title,description,false,true);worker.execute(()->{
   try{job.run();ui(()->{if(epoch==id&&!pairing&&!documents.pending()&&spinner.getVisibility()==View.VISIBLE)state("انجام شد","عملیات با موفقیت پایان یافت.",false,false);});}
   catch(Exception e){final String kind=ConnectionFailure.classify(e);ui(()->{if(epoch!=id)return;if(!pairing&&session!=null&&("expired".equals(kind)||"security".equals(kind))){
     String reason="expired".equals(kind)?"نشست معتبر نیست. دوباره به رایانه وصل شو.":"هویت رایانه تأیید نشد. اتصال را متوقف کردیم. کد تازه را در رایانه بررسی کن.";
     if(page==Page.BROWSER)browserPcLost(reason);else{home();state("اتصال پایان یافت",reason,true,false);}
     return;
   }
   if(page==Page.BROWSER&&!pairing&&"network".equals(kind)){browserPcLost("دسترسی به رایانه برقرار نشد؛ مرور اینترنت گوشی ادامه دارد.");return;}if(pairing||connectionStep){if(pendingSession!=null)pendingSession.close();pendingSession=null;home();wizardStep.setText("گام ۱ از ۳  •  یافتن دستگاه");}String message=switch(kind){case "security"->"هویت رایانه تأیید نشد. ساعت دستگاه‌ها و QR تازه را بررسی کنید؛ هشدار امنیتی را نادیده نگیرید.";case "expired"->"کد یا مجوز اتصال معتبر نیست. در رایانه جفت‌سازی را دوباره باز کن.";case "denied"->"درخواست رد شد، نشست پایان یافته یا تأیید لازم انجام نشده است. QR یا نشست تازه بسازید.";case "network"->"دسترسی به رایانه برقرار نشد. اتصال Wi-Fi، شبکهٔ یکسان و پنجرهٔ H Suite را بررسی کنید.";case "timeout"->"زمان انتظار پایان یافت. بررسی کنید درخواست رایانه تأیید شده باشد و دوباره تلاش کنید.";case "conflict"->"ابزار موردنظر در رایانه آماده نیست. H Suite مربوطه را بررسی کنید.";default->"عملیات کامل نشد. اتصال و فایل منتخب را بررسی کنید.";};state("عملیات ناموفق",message,true,false);});}
   finally{ui(()->{if(epoch==id){
     setBusy(documents.pending());
     Runnable first=initialDownloads;initialDownloads=null;
     if(first!=null&&!busy)first.run();
     else if(!busy&&pendingShare!=null&&!shareOffered)offerPendingShare();
   }});}
 });}
 private void closeSessions(){if(managedVideo!=null){managedVideo.close();managedVideo=null;}connectionHandler.removeCallbacks(checkExpiry);connectionHandler.removeCallbacks(checkHealth);health=SessionHealth.Result.OK;stopAudio("");audioState=null;audioToggle=null;audioInfo=null;audioTitle=null;if(session!=null)session.close();if(pendingSession!=null)pendingSession.close();session=null;pendingSession=null;}
 @Override protected void onDestroy(){disposeBrowser();clearDownloadPage();pendingShare=null;if(managedVideo!=null){managedVideo.close();managedVideo=null;}connectionHandler.removeCallbacks(checkExpiry);epoch++;documents.reset();initialDownloads=null;
   if(PlaybackService.owns(session)){
     PlaybackService.detach(session,playbackObserver);session.cancelActiveRequest();session=null;
     if(pendingSession!=null){pendingSession.close();pendingSession=null;}
   }else closeSessions();
   worker.shutdownNow();healthWorker.shutdownNow();connectionHandler.removeCallbacks(checkHealth);discard();super.onDestroy();}
}
