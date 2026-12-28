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
 private TextView status,statusTitle,statusMark;
 private ProgressBar spinner;
 private EditText qr,clip;
 private final ArrayList<View> actions=new ArrayList<>();
 private final ExecutorService worker=Executors.newSingleThreadExecutor();
 private Session session,pendingSession;
 private volatile int epoch;
 private volatile boolean busy;
 private File cached;
 private boolean light,helpOpen,compatibility;
 private int background,surface,raised,ink,muted,accent,onAccent,stroke;
 private static final int UPLOAD=11,SAVE=12,QR_SCAN=13;
 int dp(float n){return Math.round(n*getResources().getDisplayMetrics().density);}

 @Override public void onCreate(Bundle b){
   super.onCreate(b);light=getPreferences(MODE_PRIVATE).getBoolean("light",false);
   getWindow().addFlags(WindowManager.LayoutParams.FLAG_SECURE);
   getWindow().setSoftInputMode(WindowManager.LayoutParams.SOFT_INPUT_ADJUST_RESIZE);
   home();
   if(Build.VERSION.SDK_INT>=33)getWindow().getDecorView().post(()->{if(isDestroyed()||isFinishing())return;try{getOnBackInvokedDispatcher().registerOnBackInvokedCallback(android.window.OnBackInvokedDispatcher.PRIORITY_DEFAULT,()->{if(session!=null||busy)home();else finish();});}catch(RuntimeException e){reportStartup(e);}});
 }
 private void palette(){
   background=light?0xffeef5f7:0xff081a28;surface=light?0xffffffff:0xff112c3b;raised=light?0xffe6f4f3:0xff173b49;
   ink=light?0xff123044:0xfff0f9ff;muted=light?0xff496571:0xffadc8d2;accent=light?0xff08776f:0xff83e5d3;onAccent=light?Color.WHITE:0xff102f35;stroke=light?0xffc7dfe0:0xff31525d;

 }
 private GradientDrawable rounded(int fill,float radius,int border){GradientDrawable d=new GradientDrawable();d.setColor(fill);d.setCornerRadius(dp(radius));if(border!=0)d.setStroke(dp(1),border);return d;}
 private LinearLayout vertical(){LinearLayout l=new LinearLayout(this);l.setOrientation(LinearLayout.VERTICAL);return l;}
 private LinearLayout row(){LinearLayout l=new LinearLayout(this);l.setOrientation(LinearLayout.HORIZONTAL);l.setGravity(Gravity.CENTER_VERTICAL);return l;}
 private void gap(LinearLayout l,int n){View v=new View(this);l.addView(v,new LinearLayout.LayoutParams(-1,dp(n)));}
 private TextView label(String t,int size,int color,boolean bold){TextView v=new TextView(this);v.setText(t);v.setTextSize(size);v.setTextColor(color);v.setLineSpacing(dp(2),1.08f);if(bold)v.setTypeface(Typeface.DEFAULT,Typeface.BOLD);return v;}
 private TextView text(LinearLayout host,String t,int size,int color,boolean bold){TextView v=label(t,size,color,bold);host.addView(v,new LinearLayout.LayoutParams(-1,-2));return v;}
 private LinearLayout card(LinearLayout host,int fill){LinearLayout l=vertical();if(compatibility)l.setBackgroundColor(fill);else l.setBackground(rounded(fill,20,stroke));l.setPadding(dp(16),dp(15),dp(16),dp(15));LinearLayout.LayoutParams p=new LinearLayout.LayoutParams(-1,-2);p.setMargins(0,0,0,dp(12));host.addView(l,p);return l;}
 private void chip(LinearLayout host,String s){TextView v=label(s,12,accent,true);v.setGravity(Gravity.CENTER);v.setPadding(dp(10),dp(7),dp(10),dp(7));if(compatibility)v.setBackgroundColor(raised);else v.setBackground(rounded(raised,16,stroke));host.addView(v,new LinearLayout.LayoutParams(-2,-2));}
 private void layout(boolean homeScreen,String toolTitle,String hostIp){
   palette();actions.clear();FrameLayout root=new FrameLayout(this);
   if(compatibility)root.setBackgroundColor(background);else root.setBackground(new GradientDrawable(GradientDrawable.Orientation.TL_BR,new int[]{background,light?0xffe0f0ef:0xff102d3a,background}));
   ScrollView sc=new ScrollView(this);sc.setFillViewport(true);sc.setClipToPadding(false);sc.setVerticalScrollBarEnabled(false);root.addView(sc,new FrameLayout.LayoutParams(-1,-1));
   pendingRoot=root;pendingScroll=sc;
   LinearLayout outer=vertical();outer.setGravity(Gravity.CENTER_HORIZONTAL);outer.setPadding(dp(16),dp(12),dp(16),dp(24));sc.addView(outer,new ScrollView.LayoutParams(-1,-2));
   panel=vertical();panel.setLayoutDirection(View.LAYOUT_DIRECTION_RTL);int wide=getResources().getConfiguration().screenWidthDp;outer.addView(panel,new LinearLayout.LayoutParams(wide>620?dp(560):-1,-2));
   LinearLayout toolbar=row();panel.addView(toolbar,new LinearLayout.LayoutParams(-1,-2));
   if(!compatibility){ImageView logo=new ImageView(this);logo.setImageResource(R.drawable.hsuite_icon);toolbar.addView(logo,new LinearLayout.LayoutParams(dp(42),dp(42)));}
   LinearLayout brand=vertical();LinearLayout.LayoutParams bp=new LinearLayout.LayoutParams(0,-2,1);bp.setMarginStart(dp(11));toolbar.addView(brand,bp);
   TextView brandName=text(brand,"H Suite",20,ink,true);brandName.setGravity(Gravity.START);brandName.setTextDirection(View.TEXT_DIRECTION_LTR);text(brand,"همراه رایانه",12,muted,false);
   if(homeScreen){Button theme=compact(light?"تم تیره":"تم روشن",false);theme.setContentDescription(light?"تغییر به تم تیره":"تغییر به تم روشن");toolbar.addView(theme,new LinearLayout.LayoutParams(-2,dp(48)));theme.setOnClickListener(v->{if(busy)return;light=!light;getPreferences(MODE_PRIVATE).edit().putBoolean("light",light).apply();String value=qr==null?"":qr.getText().toString();home();qr.setText(value);});}
   else chip(toolbar,"● خصوصی");
   gap(panel,16);LinearLayout hero=card(panel,surface);text(hero,homeScreen?"رایانه‌تان، همیشه نزدیک":toolTitle,24,ink,true);gap(hero,5);text(hero,homeScreen?"فایل‌ها، رسانه و کلیپ‌بورد را در همان شبکهٔ محلی مدیریت کنید.":"اتصال به "+hostIp+" • نشست خصوصی",14,muted,false);
   if(homeScreen){gap(hero,10);chip(hero,"◈ بدون سرور خارجی · نشست ۱۵ دقیقه‌ای");}
   LinearLayout statusCard=card(panel,raised),statusRow=row();statusCard.addView(statusRow,new LinearLayout.LayoutParams(-1,-2));statusMark=label("●",20,accent,true);statusMark.setGravity(Gravity.CENTER);statusRow.addView(statusMark,new LinearLayout.LayoutParams(dp(28),dp(32)));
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
 private Button compact(String label,boolean primary){Button b=new Button(this);b.setText(label);b.setAllCaps(false);b.setTextSize(14);b.setTextColor(primary?onAccent:ink);b.setTypeface(Typeface.DEFAULT,Typeface.BOLD);if(compatibility)b.setBackgroundTintList(ColorStateList.valueOf(primary?accent:raised));else b.setBackground(new RippleDrawable(ColorStateList.valueOf(primary?0x33000000:0x3383e5d3),rounded(primary?accent:raised,14,primary?0:stroke),null));b.setPadding(dp(13),dp(9),dp(13),dp(9));b.setMinHeight(dp(48));b.setMinimumHeight(dp(48));b.setMinWidth(dp(48));return b;}
 private Button button(LinearLayout host,String s,boolean primary,Runnable action){Button b=compact(s,primary);LinearLayout.LayoutParams p=new LinearLayout.LayoutParams(-1,-2);p.setMargins(0,dp(7),0,0);host.addView(b,p);actions.add(b);b.setOnClickListener(v->{if(!busy)action.run();});return b;}
 private void pairButtons(LinearLayout host,String l1,Runnable a1,String l2,Runnable a2){LinearLayout r=row();host.addView(r,new LinearLayout.LayoutParams(-1,-2));Button b1=compact(l1,false),b2=compact(l2,false);LinearLayout.LayoutParams p=new LinearLayout.LayoutParams(0,-2,1);p.setMarginEnd(dp(6));r.addView(b1,p);r.addView(b2,new LinearLayout.LayoutParams(0,-2,1));actions.add(b1);actions.add(b2);b1.setOnClickListener(v->{if(!busy)a1.run();});b2.setOnClickListener(v->{if(!busy)a2.run();});}
 private EditText input(LinearLayout host,String hint,int lines,boolean pairing){EditText e=new EditText(this);e.setHint(hint);e.setTextColor(ink);e.setHintTextColor(muted);e.setTextSize(15);e.setMinLines(lines);e.setMinHeight(dp(48));e.setMaxLines(pairing?4:8);e.setGravity(Gravity.TOP|Gravity.START);if(!compatibility)e.setBackground(rounded(background,14,stroke));e.setPadding(dp(13),dp(13),dp(13),dp(13));e.setSaveEnabled(false);e.setImportantForAutofill(View.IMPORTANT_FOR_AUTOFILL_NO);
   e.setInputType(InputType.TYPE_CLASS_TEXT|InputType.TYPE_TEXT_FLAG_MULTI_LINE|InputType.TYPE_TEXT_FLAG_NO_SUGGESTIONS);
   if(pairing){e.setTextDirection(View.TEXT_DIRECTION_LTR);e.setLayoutDirection(View.LAYOUT_DIRECTION_LTR);e.setFilters(new InputFilter[]{new InputFilter.LengthFilter(256)});}host.addView(e,new LinearLayout.LayoutParams(-1,-2));return e;}
 private void state(String title,String message,boolean error,boolean running){statusTitle.setText(title);status.setText(message);statusMark.setText(error?"!":running?"◌":"●");statusMark.setTextColor(error?(light?0xffad391b:0xffffb193):accent);spinner.setVisibility(running?View.VISIBLE:View.GONE);}
 private void setBusy(boolean value){busy=value;for(View v:actions){v.setEnabled(!value);v.setAlpha(value?.55f:1f);}}
 private AlertDialog.Builder dialog(){return new AlertDialog.Builder(this,light?android.R.style.Theme_Material_Light_Dialog_Alert:android.R.style.Theme_Material_Dialog_Alert);}
 private void home(){
   if(compatibility){buildHome();return;}
   UiRecovery.render(this::buildHome,()->{compatibility=true;buildHome();},MainActivity::reportStartup);
 }
 private void buildHome(){
   epoch++;closeSessions();busy=false;discard();layout(true,"","");state(compatibility?"حالت سازگاری":"آمادهٔ اتصال",compatibility?"رابط ساده فعال شد. اتصال امن و جستجو در دسترس است.":"هر دو دستگاه باید در یک شبکهٔ مطمئن باشند.",false,false);
   LinearLayout c=card(body,surface);text(c,"جفت‌سازی امن",18,ink,true);gap(c,5);
   text(c,"ابتدا جفت‌سازی اندروید را در H Center فعال کنید؛ سپس یکی از سه روش زیر را انتخاب کنید. هیچ دستگاهی بدون تأیید شما متصل نمی‌شود.",14,muted,false);
   button(c,"۱. ورود دستی IP و پورت",false,()->manualPair(""));
   button(c,"۲. اسکن QR با دوربین",true,()->startActivityForResult(new Intent(this,QrScanActivity.class),QR_SCAN));
   button(c,"۳. یافتن خودکار رایانه در شبکه",false,this::discover);
   gap(c,12);text(c,"یا متن کامل QR را وارد کنید:",13,muted,false);
   qr=input(c,"HSUITE1 | کد جفت‌سازی",3,true);
   button(c,"چسباندن کد از کلیپ‌بورد",false,()->{ClipboardManager clipboard=(ClipboardManager)getSystemService(CLIPBOARD_SERVICE);ClipData d=clipboard.getPrimaryClip();if(d==null||d.getItemCount()==0||d.getItemAt(0).getText()==null){state("کدی وجود ندارد","متن QR را از رایانه کپی کنید.",true,false);return;}qr.setText(d.getItemAt(0).getText());state("کد وارد شد","فقط در صورت تطبیق با رایانهٔ خودتان اتصال را بزنید.",false,false);});
   button(c,"اتصال با کد",true,this::startPair);
   Button guide=button(c,helpOpen?"راهنمای اتصال ▲":"راهنمای اتصال ▼",false,()->{helpOpen=!helpOpen;String code=qr.getText().toString();home();qr.setText(code);});
   if(helpOpen){gap(c,12);text(c,"۱. گوشی و رایانه را به یک شبکهٔ مطمئن وصل کنید. در H Center ابزار دلخواه و جفت‌سازی امن را باز کنید.",14,muted,false);gap(c,7);text(c,"۲. QR را اسکن کنید یا IP، پورت، اثرانگشت گواهی و کد یک‌بارمصرف نمایش‌داده‌شده در رایانه را وارد کنید.",14,muted,false);gap(c,7);text(c,"۳. یافتن خودکار فقط نشانی رایانه را پیدا می‌کند؛ برای اتصال، تأیید رمزنگاری‌شده و تأیید روی رایانه لازم است.",14,muted,false);}
   LinearLayout tools=card(body,surface);text(tools,"ابزارهای H Suite",18,ink,true);gap(tools,4);text(tools,"ابزار دلخواه را روی رایانه باز کنید و متصل شوید.",13,muted,false);gap(tools,8);
   String[] names={"وضعیت برنامه‌ها","انتقال فایل","نگارخانه","کلیپ‌بورد","کنترل رسانه و دانلود"};
   String[] desc={"مشاهدهٔ برنامه‌های متصل","ارسال و دریافت فایل منتخب","تصاویر انتخاب‌شدهٔ رایانه","ارسال و دریافت متن با تأیید","پخش موسیقی و صف دانلود"};
   String[] marks={"▦","⇄","▧","▤","♫"};
   ArrayList<View> result=new ArrayList<>();ArrayList<String> keys=new ArrayList<>();
   LinearLayout list=vertical();search(tools,"جستجو در ابزارها",result,keys);
   tools.addView(list,new LinearLayout.LayoutParams(-1,-2));
   for(int i=0;i<names.length;i++){String tool=names[i];View entry=modulePreview(list,marks[i],tool,desc[i]);entry.setMinimumHeight(dp(52));entry.setFocusable(true);if(!compatibility)entry.setBackground(new RippleDrawable(ColorStateList.valueOf(0x3383e5d3),rounded(Color.TRANSPARENT,12,0),null));entry.setContentDescription(tool+"، راهنمای اتصال");entry.setOnClickListener(v->{if(!busy)dialog().setTitle(tool).setMessage("این ابزار را در H Center روی رایانه باز کنید و «جفت‌سازی امن اندروید» را بزنید. سپس کد QR را در این برنامه وارد کنید.").setPositiveButton("متوجه شدم",null).show();});result.add(entry);keys.add(tool+" "+desc[i]);}
   text(body,"◈  هیچ اتصال عمومی، حساب ابری یا دسترسی به کل حافظه لازم نیست.",12,muted,false);mount();
 }
 private View modulePreview(LinearLayout host,String mark,String title,String description){LinearLayout r=row();r.setPadding(0,dp(5),0,dp(5));host.addView(r,new LinearLayout.LayoutParams(-1,-2));TextView icon=label(mark,20,accent,true);icon.setGravity(Gravity.CENTER);if(compatibility)icon.setBackgroundColor(raised);else icon.setBackground(rounded(raised,12,stroke));r.addView(icon,new LinearLayout.LayoutParams(dp(42),dp(42)));LinearLayout t=vertical();LinearLayout.LayoutParams p=new LinearLayout.LayoutParams(0,-2,1);p.setMarginStart(dp(10));r.addView(t,p);text(t,title,14,ink,true);text(t,description,12,muted,false);return r;}
 private void search(LinearLayout host,String hint,ArrayList<View> rows,ArrayList<String> keys){LinearLayout r=row();host.addView(r,new LinearLayout.LayoutParams(-1,-2));EditText field=new EditText(this);field.setSingleLine(true);field.setHint(hint);field.setTextColor(ink);field.setHintTextColor(muted);field.setTextSize(14);field.setMinHeight(dp(48));field.setPadding(dp(12),0,dp(12),0);if(!compatibility)field.setBackground(rounded(background,14,stroke));field.setSaveEnabled(false);field.setImportantForAutofill(View.IMPORTANT_FOR_AUTOFILL_NO);field.setInputType(InputType.TYPE_CLASS_TEXT|InputType.TYPE_TEXT_FLAG_NO_SUGGESTIONS);r.addView(field,new LinearLayout.LayoutParams(0,dp(48),1));Button clear=compact("پاک",false);LinearLayout.LayoutParams p=new LinearLayout.LayoutParams(-2,dp(48));p.setMarginStart(dp(5));r.addView(clear,p);clear.setContentDescription("پاک کردن جستجو");clear.setOnClickListener(v->field.setText(""));TextView empty=text(host,"موردی پیدا نشد. جستجو را پاک کنید.",13,muted,false);empty.setVisibility(View.GONE);field.addTextChangedListener(new TextWatcher(){public void beforeTextChanged(CharSequence s,int a,int c,int f){}public void onTextChanged(CharSequence s,int a,int b,int c){int shown=0;for(int i=0;i<rows.size();i++){boolean match=SearchFilter.matches(keys.get(i),s.toString());rows.get(i).setVisibility(match?View.VISIBLE:View.GONE);if(match)shown++;}empty.setVisibility(shown==0?View.VISIBLE:View.GONE);}public void afterTextChanged(Editable e){}});}
 private void manualPair(String discovered){
   LinearLayout form=vertical();form.setPadding(dp(20),dp(8),dp(20),dp(8));
   text(form,"نشانی و دو مقدار امنیتی را دقیقاً از صفحهٔ جفت‌سازی رایانه وارد کنید. IP به‌تنهایی اجازهٔ اتصال نمی‌دهد.",14,muted,false);
   EditText ip=input(form,"IP رایانه (مثلاً 192.168.1.2)",1,true);ip.setSingleLine(true);ip.setText(discovered);
   EditText port=input(form,"پورت HTTPS",1,true);port.setSingleLine(true);port.setInputType(InputType.TYPE_CLASS_NUMBER);port.setText("17484");
   EditText pin=input(form,"اثرانگشت SHA-256 (۶۴ نویسه)",2,true);pin.setFilters(new InputFilter[]{new InputFilter.LengthFilter(80)});
   EditText code=input(form,"کد یک‌بارمصرف (۴۸ نویسه)",2,true);code.setFilters(new InputFilter[]{new InputFilter.LengthFilter(64)});
   ScrollView scroll=new ScrollView(this);scroll.addView(form);
   AlertDialog d=dialog().setTitle("ورود دستی امن").setView(scroll).setNegativeButton("لغو",null).setPositiveButton("ادامه",null).create();
   d.setOnShowListener(v->d.getButton(AlertDialog.BUTTON_POSITIVE).setOnClickListener(w->{
     try{String payload=Pairing.manualPayload(ip.getText().toString(),port.getText().toString(),pin.getText().toString(),code.getText().toString());qr.setText(payload);pin.setText("");code.setText("");d.dismiss();startPair();}
     catch(IllegalArgumentException ex){code.setError("IP خصوصی، پورت 17484 و مقادیر امنیتی معتبر لازم‌اند.");}
   }));d.show();
 }
 private void discover(){
   final int id=epoch;
   run("در حال یافتن H Suite","فقط شبکهٔ محلی؛ اطلاعات حساب یا فایل منتقل نمی‌شود.",false,()->{
     java.util.List<String> hosts=LanDiscovery.find();
     ui(()->{if(epoch!=id)return;
       if(hosts.isEmpty()){state("رایانه پیدا نشد","جفت‌سازی را در H Center فعال کنید. در صورت محدودیت شبکه، از QR یا ورود دستی استفاده کنید.",true,false);return;}
       state("رایانه پیدا شد","برای تأیید هویت، رایانه را انتخاب کنید.",false,false);
       String[] labels=hosts.toArray(new String[0]);dialog().setTitle("رایانه‌های آمادهٔ جفت‌سازی").setItems(labels,(d,which)->{
         String selected=labels[which];
         dialog().setTitle("تأیید هویت رایانه "+selected).setMessage("رایانه پیدا شد ولی هنوز قابل اعتماد نیست. QR همین رایانه را اسکن کنید یا مقادیر امنیتی آن را وارد کنید.").setNegativeButton("لغو",null).setNeutralButton("ورود دستی",(x,y)->manualPair(selected)).setPositiveButton("اسکن QR",(x,y)->startActivityForResult(new Intent(this,QrScanActivity.class),QR_SCAN)).show();
       }).setNegativeButton("لغو",null).show();
     });
   });
 }
 private void startPair(){
   final Pairing p;try{p=Pairing.parse(qr.getText().toString());}catch(Exception e){state("کد جفت‌سازی نامعتبر است","کد کامل HSUITE1 را از QR رایانه وارد کنید.",true,false);return;}
   dialog().setTitle("این رایانه را تأیید می‌کنید؟").setMessage("اتصال فقط به آدرس "+p.ip+" برقرار می‌شود و گواهی همان QR بررسی خواهد شد. در رایانه نیز تأیید لازم است.").setNegativeButton("لغو",null).setPositiveButton("اتصال",(d,w)->{
     ((InputMethodManager)getSystemService(INPUT_METHOD_SERVICE)).hideSoftInputFromWindow(qr.getWindowToken(),0);qr.setText("");Session next=new Session(p);pendingSession=next;final int id=epoch;
     run("بررسی ارتباط امن","در حال ارتباط با رایانه و بررسی گواهی…",true,()->{JSONObject info=next.pair(()->ui(()->{if(epoch==id)state("منتظر تأیید رایانه","در صورت نمایش درخواست، آن را در رایانه تأیید کنید.",false,true);}));ui(()->{if(epoch==id){session=next;pendingSession=null;try{tools(info);}catch(RuntimeException e){reportStartup(e);compatibility=true;home();state("اتصال پایان یافت","رابط سازگار فعال شد. برای اتصال مجدد QR تازه بسازید.",true,false);}}});});
   }).show();
 }
 private void tools(JSONObject info){
   String mode=info.optString("mode");String title=switch(mode){case "dashboard"->"برنامه‌های متصل";case "drop"->"انتقال فایل";case "gallery"->"نگارخانه";case "remote"->"کنترل رسانه و دانلود";case "clipboard"->"کلیپ‌بورد";default->"H Suite";};
   layout(false,title,session.pairing.ip);state("جفت‌سازی موفق","فقط ابزار انتخاب‌شده در رایانه فعال است. مدت نشست حداکثر ۱۵ دقیقه.",false,false);
   if(mode.equals("dashboard")){LinearLayout c=card(body,surface);text(c,"▦  وضعیت H Suite",18,ink,true);gap(c,8);TextView box=text(c,"برای مشاهدهٔ برنامه‌های روشن، تازه‌سازی کنید.",15,muted,false);button(c,"⟳  تازه‌سازی وضعیت",true,()->run("بررسی وضعیت","در حال دریافت فهرست برنامه‌ها…",false,()->{String value=session.get("/status");ui(()->box.setText(value.trim().isEmpty()?"برنامه‌ای گزارش نشده":value));}));}
   if(mode.equals("remote")){String[] names={"پخش یا مکث","بعدی","قبلی","توقف موسیقی","مکث دانلودهای قابل ادامه","ادامه دانلودها"};LinearLayout media=card(body,surface);text(media,"♫  پخش رسانه",18,ink,true);gap(media,7);pairButtons(media,"⏯  "+names[0],()->control(1,names[0]),"■  "+names[3],()->control(4,names[3]));gap(media,7);pairButtons(media,"⏭  "+names[1],()->control(2,names[1]),"⏮  "+names[2],()->control(3,names[2]));LinearLayout downloads=card(body,surface);text(downloads,"⇣  صف دانلود",18,ink,true);button(downloads,names[4],false,()->control(5,names[4]));button(downloads,names[5],true,()->control(6,names[5]));}
   if(mode.equals("clipboard")){LinearLayout c=card(body,surface);text(c,"▤  متن مشترک",18,ink,true);gap(c,8);text(c,"دریافت یا ارسال باید در رایانه تأیید شود.",13,muted,false);gap(c,8);clip=input(c,"متن برای تبادل",5,false);clip.setFilters(new InputFilter[]{new InputFilter.LengthFilter(8192)});
      button(c,"ارسال متن به رایانه  ←",true,()->{String value=clip.getText().toString();if(!value.isEmpty())run("ارسال متن","منتظر تأیید رایانه…",false,()->session.post("/clip/write",value));});
      button(c,"دریافت متن از رایانه",false,()->run("دریافت متن","منتظر تأیید رایانه…",false,()->{String value=session.post("/clip/read","");ui(()->clip.setText(value));}));
      button(c,"کپی متن در گوشی",false,()->{((ClipboardManager)getSystemService(CLIPBOARD_SERVICE)).setPrimaryClip(ClipData.newPlainText("H Suite",clip.getText().toString()));state("متن کپی شد","می‌توانید آن را در برنامهٔ موردنظرتان بچسبانید.",false,false);});}
   if(mode.equals("drop")){LinearLayout send=card(body,surface);text(send,"⇄  ارسال به رایانه",18,ink,true);text(send,"یک فایل منتخب • حداکثر ۲۵۶ مگابایت",13,muted,false);button(send,"انتخاب فایل",true,()->{Intent i=new Intent(Intent.ACTION_OPEN_DOCUMENT);i.setType("*/*");i.addCategory(Intent.CATEGORY_OPENABLE);startActivityForResult(i,UPLOAD);});}
   JSONArray names=info.optJSONArray("names");
   if(mode.equals("gallery")||mode.equals("drop")){LinearLayout selected=card(body,surface);int count=names==null?0:names.length();text(selected,mode.equals("gallery")?"تصاویر انتخاب‌شده":"فایل‌های آمادهٔ دریافت",18,ink,true);text(selected,count==0?"هنوز موردی در رایانه انتخاب نشده است.":count+" مورد انتخاب‌شده در این نشست",13,muted,false);
     ArrayList<View> results=new ArrayList<>();ArrayList<String> keys=new ArrayList<>();if(count>0){gap(selected,8);search(selected,"جستجو در موارد منتخب",results,keys);}
     for(int i=0;i<count;i++){final int id=i;String name=names.optString(i);LinearLayout item=card(selected,raised);results.add(item);keys.add(name);TextView fileName=text(item,(mode.equals("gallery")?"▧  ":"▤  ")+name,15,ink,true);fileName.setMaxLines(3);fileName.setEllipsize(TextUtils.TruncateAt.END);gap(item,5);if(mode.equals("gallery"))pairButtons(item,"نمایش",()->fetch(id,name,true),"ذخیره",()->fetch(id,name,false));else button(item,"⇣  ذخیره فایل",false,()->fetch(id,name,false));}}
   Button disconnect=compact("قطع ارتباط و بازگشت",false);body.addView(disconnect,new LinearLayout.LayoutParams(-1,dp(52)));disconnect.setOnClickListener(v->home());gap(body,10);text(body,"برای لغو دسترسی از سمت رایانه، پنجرهٔ نشست را ببندید.",12,muted,false);mount();
 }
 private void control(int id,String label){run(label,"در حال ارسال فرمان محدود به H Suite…",false,()->session.post("/control/"+id,""));}
 private void fetch(int id,String name,boolean preview){
   final Session current=session;final int requestEpoch=epoch;run(preview?"دریافت تصویر":"دریافت فایل","در حال انتقال منتخب شما…",false,()->{
     File f=File.createTempFile("transfer-",".tmp",getCacheDir());boolean ok=false;try(FileOutputStream out=new FileOutputStream(f)){current.download(id,out);ok=true;}finally{if(!ok)f.delete();}
     runOnUiThread(()->{if(isDestroyed()||isFinishing()||epoch!=requestEpoch){f.delete();return;}discard();cached=f;
       if(preview){BitmapFactory.Options bounds=new BitmapFactory.Options();bounds.inJustDecodeBounds=true;BitmapFactory.decodeFile(f.getPath(),bounds);if(bounds.outWidth<=0||bounds.outHeight<=0){state("تصویر قابل نمایش نیست","فایل را در رایانه بررسی کنید.",true,false);discard();return;}
         BitmapFactory.Options opt=new BitmapFactory.Options();opt.inSampleSize=Math.max(1,Math.max(bounds.outWidth,bounds.outHeight)/1024+1);Bitmap bmp=BitmapFactory.decodeFile(f.getPath(),opt);if(bmp==null){state("تصویر قابل نمایش نیست","فایل را در رایانه بررسی کنید.",true,false);discard();return;}ImageView img=new ImageView(this);img.setAdjustViewBounds(true);img.setImageBitmap(bmp);img.setContentDescription(name);dialog().setTitle(name).setView(img).setPositiveButton("بستن",(d,w)->discard()).setOnDismissListener(d->discard()).show();
       }else{Intent intent=new Intent(Intent.ACTION_CREATE_DOCUMENT);intent.setType("application/octet-stream");intent.addCategory(Intent.CATEGORY_OPENABLE);intent.putExtra(Intent.EXTRA_TITLE,name.replace('/','_').replace('\\','_'));startActivityForResult(intent,SAVE);}
     });
   });
 }
 @Override protected void onActivityResult(int request,int result,Intent data){super.onActivityResult(request,result,data);if(request==QR_SCAN){if(result==RESULT_OK&&data!=null){String raw=data.getStringExtra(QrScanActivity.EXTRA_RESULT);try{Pairing.parse(raw);qr.setText(raw);startPair();}catch(Exception ex){state("QR نامعتبر","فقط کد جفت‌سازی H Suite پذیرفته می‌شود.",true,false);}}return;}if(result!=RESULT_OK||data==null||data.getData()==null){if(request==SAVE)discard();return;}if(session==null)return;Uri uri=data.getData();final Session current=session;
   if(request==UPLOAD){dialog().setTitle("ارسال فایل منتخب؟").setMessage("فقط همین فایل پس از تأیید رایانه ارسال می‌شود.").setNegativeButton("لغو",null).setPositiveButton("ارسال",(d,w)->run("ارسال فایل","منتظر تأیید رایانه و انتقال فایل…",false,()->{long size=-1;try(Cursor q=getContentResolver().query(uri,new String[]{OpenableColumns.SIZE},null,null,null)){if(q!=null&&q.moveToFirst()&&!q.isNull(0))size=q.getLong(0);}if(size<=0||size>Session.LIMIT)throw new IOException("Invalid size");try(InputStream in=getContentResolver().openInputStream(uri)){if(in==null)throw new IOException();current.upload(in,size);}})).show();
   }else if(request==SAVE&&cached!=null){File f=cached;run("ذخیره فایل","در حال نوشتن در محل انتخاب‌شده…",false,()->{try(InputStream in=new FileInputStream(f);OutputStream out=getContentResolver().openOutputStream(uri,"w")){if(out==null)throw new IOException();Session.copy(in,out,f.length(),true);}finally{ui(this::discard);}});}}
 private void discard(){if(cached!=null){cached.delete();cached=null;}}
 private interface Job{void run()throws Exception;}
 private void ui(Runnable r){runOnUiThread(()->{if(!isDestroyed()&&!isFinishing())r.run();});}
 private void run(String title,String description,boolean pairing,Job job){if(busy)return;setBusy(true);int id=epoch;state(title,description,false,true);worker.execute(()->{
   try{job.run();ui(()->{if(epoch==id&&!pairing&&spinner.getVisibility()==View.VISIBLE)state("انجام شد","عملیات با موفقیت پایان یافت.",false,false);});}
   catch(Exception e){final String kind=ConnectionFailure.classify(e);ui(()->{if(epoch!=id)return;if(pairing){if(pendingSession!=null)pendingSession.close();pendingSession=null;}String message=switch(kind){case "security"->"هویت رایانه تأیید نشد. ساعت دستگاه‌ها و QR تازه را بررسی کنید؛ هشدار امنیتی را نادیده نگیرید.";case "denied"->"درخواست رد شد، نشست پایان یافته یا تأیید لازم انجام نشده است. QR یا نشست تازه بسازید.";case "network"->"دسترسی به رایانه برقرار نشد. اتصال Wi-Fi، شبکهٔ یکسان و پنجرهٔ H Suite را بررسی کنید.";case "timeout"->"زمان انتظار پایان یافت. بررسی کنید درخواست رایانه تأیید شده باشد و دوباره تلاش کنید.";case "conflict"->"ابزار موردنظر در رایانه آماده نیست. H Suite مربوطه را بررسی کنید.";default->"عملیات کامل نشد. اتصال و فایل منتخب را بررسی کنید.";};state("عملیات ناموفق",message,true,false);});}
   finally{ui(()->{if(epoch==id)setBusy(false);});}
 });}
 private void closeSessions(){if(session!=null)session.close();if(pendingSession!=null)pendingSession.close();session=null;pendingSession=null;}
 @Override protected void onDestroy(){epoch++;closeSessions();worker.shutdownNow();discard();super.onDestroy();}
}