package ir.hsuite.companion;
import android.app.*;
import android.content.*;
import android.os.*;
import android.database.Cursor;
import android.graphics.*;
import android.net.Uri;
import android.provider.OpenableColumns;
import android.view.*;
import android.widget.*;
import java.io.*;
import java.util.concurrent.*;
import org.json.*;
public final class MainActivity extends Activity {
 private LinearLayout panel;
 private TextView status;
 private EditText qr,clip;
 private final ExecutorService worker=Executors.newSingleThreadExecutor();
 private Session session,pendingSession;
 private volatile int epoch;
 private volatile boolean busy;

 private File cached;
 private static final int UPLOAD=11,SAVE=12;
 int dp(int n){return Math.round(n*getResources().getDisplayMetrics().density);}
 @Override public void onCreate(Bundle b){super.onCreate(b);getWindow().addFlags(WindowManager.LayoutParams.FLAG_SECURE);getWindow().setStatusBarColor(0xff10263a);getWindow().setNavigationBarColor(0xff10263a);home();if(Build.VERSION.SDK_INT>=33)getOnBackInvokedDispatcher().registerOnBackInvokedCallback(android.window.OnBackInvokedDispatcher.PRIORITY_DEFAULT,()->{if(session!=null&&!busy)home();else finish();});}
 private void layout(String title){
   ScrollView sc=new ScrollView(this);sc.setFillViewport(true);sc.setBackgroundColor(0xff10263a);
   panel=new LinearLayout(this);panel.setOrientation(LinearLayout.VERTICAL);panel.setPadding(dp(20),dp(20),dp(20),dp(32));panel.setLayoutDirection(View.LAYOUT_DIRECTION_RTL);
   sc.addView(panel);setContentView(sc);
   TextView h=text(title,28);h.setTextColor(0xffa5f5e7);
   status=text("",15);status.setAccessibilityLiveRegion(View.ACCESSIBILITY_LIVE_REGION_POLITE);
 }
 private TextView text(String value,int size){TextView t=new TextView(this);t.setText(value);t.setTextColor(0xfff0f9ff);t.setTextSize(size);t.setPadding(0,dp(9),0,dp(9));panel.addView(t);return t;}
 private void button(String label,Runnable action){Button b=new Button(this);b.setText(label);b.setMinHeight(dp(52));b.setTextColor(0xff123044);b.setBackgroundTintList(android.content.res.ColorStateList.valueOf(0xffa5f5e7));LinearLayout.LayoutParams lp=new LinearLayout.LayoutParams(-1,-2);lp.setMargins(0,dp(6),0,dp(6));panel.addView(b,lp);b.setOnClickListener(v->{if(!busy)action.run();});}
 private EditText input(String hint,int lines){EditText e=new EditText(this);e.setHint(hint);e.setTextColor(-1);e.setHintTextColor(0xffa8bac7);e.setMinLines(lines);panel.addView(e,new LinearLayout.LayoutParams(-1,-2));return e;}
 private void home(){
   epoch++;closeSessions();busy=false;discard();layout("H Suite · اتصال خصوصی");
   status.setText("گوشی و رایانه باید در یک شبکهٔ مطمئن باشند.");
   text("در رایانه ابزار دلخواه را باز کنید و «جفت‌سازی امن اندروید» را بزنید. با دوربین گوشی QR را بخوانید، متن HSUITE1 را کپی کرده و همینجا بچسبانید. اگر دوربین متن QR را نشان نمی‌دهد، کد زیر QR رایانه را به صورت دستی وارد کنید. تاریخ و ساعت هر دو دستگاه درست باشد.",17);
   qr=input("HSUITE1 | کد جفت‌سازی",3);qr.setInputType(android.text.InputType.TYPE_CLASS_TEXT|android.text.InputType.TYPE_TEXT_FLAG_NO_SUGGESTIONS);qr.setLayoutDirection(View.LAYOUT_DIRECTION_LTR);qr.setImportantForAutofill(View.IMPORTANT_FOR_AUTOFILL_NO);qr.setSaveEnabled(false);
   button("اتصال و تأیید رایانه",()->{
     final Pairing p;
     try{p=Pairing.parse(qr.getText().toString());}catch(Exception e){status.setText("کد کامل HSUITE1 را از QR معتبر وارد کنید.");return;}
     new AlertDialog.Builder(this).setTitle("اتصال خصوصی").setMessage("اتصال فقط به "+p.ip+"؛ هویت رایانه با اثر انگشت گواهی داخل QR بررسی می‌شود. در رایانه نیز تأیید کنید.").setNegativeButton("لغو",null).setPositiveButton("اتصال",(d,w)->{
       qr.setText("");Session next=new Session(p);pendingSession=next;
       run(()->{JSONObject info=next.pair();ui(()->{session=next;pendingSession=null;tools(info);});});
     }).show();
   });
 }
 private void tools(JSONObject info){
   String mode=info.optString("mode");
   String title=switch(mode){case "dashboard"->"برنامه‌های متصل";case "drop"->"انتقال فایل";case "gallery"->"نگارخانه";case "remote"->"کنترل رسانه و دانلود";case "clipboard"->"کلیپ‌بورد";default->"H Suite";};
   layout(title);status.setText("نشست خصوصی؛ حداکثر ۱۵ دقیقه. برای قطع ارتباط پنجرهٔ رایانه را ببندید.");
   if(mode.equals("dashboard")){TextView box=text("برای مشاهده تازه‌سازی کنید.",16);button("تازه‌سازی",()->run(()->{String value=session.get("/status");ui(()->box.setText(value));}));}
   if(mode.equals("remote")){String[] names={"پخش یا مکث","بعدی","قبلی","توقف موسیقی","مکث دانلودهای قابل ادامه","ادامه دانلودها"};for(int i=0;i<6;i++){final int id=i+1;button(names[i],()->run(()->session.post("/control/"+id,"")));}}
   if(mode.equals("clipboard")){
      clip=input("متن برای تبادل",5);clip.setFilters(new android.text.InputFilter[]{new android.text.InputFilter.LengthFilter(8192)});
      button("ارسال متن با تأیید رایانه",()->{String value=clip.getText().toString();if(!value.isEmpty())run(()->session.post("/clip/write",value));});
      button("دریافت متن با تأیید رایانه",()->run(()->{String value=session.post("/clip/read","");ui(()->clip.setText(value));}));
      button("کپی متن در گوشی",()->((ClipboardManager)getSystemService(CLIPBOARD_SERVICE)).setPrimaryClip(ClipData.newPlainText("H Suite",clip.getText().toString())));
   }
   if(mode.equals("drop"))button("انتخاب فایل برای ارسال (۲۵۶ مگابایت)",()->{Intent i=new Intent(Intent.ACTION_OPEN_DOCUMENT);i.setType("*/*");i.addCategory(Intent.CATEGORY_OPENABLE);startActivityForResult(i,UPLOAD);});
   JSONArray names=info.optJSONArray("names");
   if(names!=null&&(mode.equals("gallery")||mode.equals("drop")))for(int i=0;i<names.length();i++){
      final int id=i;String name=names.optString(i);
      if(mode.equals("gallery"))button("نمایش "+name,()->fetch(id,name,true));
      button("ذخیره "+name,()->fetch(id,name,false));
   }
   button("قطع اتصال",this::home);
 }
 private void fetch(int id,String name,boolean preview){
   run(()->{
     File f=File.createTempFile("transfer-",".tmp",getCacheDir());
     boolean ok=false;
     try(FileOutputStream out=new FileOutputStream(f)){session.download(id,out);ok=true;}finally{if(!ok)f.delete();}
     ui(()->{
       discard();cached=f;
       if(preview){
         BitmapFactory.Options bounds=new BitmapFactory.Options();bounds.inJustDecodeBounds=true;BitmapFactory.decodeFile(f.getPath(),bounds);
         if(bounds.outWidth<=0||bounds.outHeight<=0){status.setText("تصویر قابل نمایش نیست.");discard();return;}
         BitmapFactory.Options opt=new BitmapFactory.Options();opt.inSampleSize=Math.max(1,Math.max(bounds.outWidth,bounds.outHeight)/1024+1);
         Bitmap bmp=BitmapFactory.decodeFile(f.getPath(),opt);
         if(bmp==null){status.setText("تصویر قابل نمایش نیست.");discard();return;}
         ImageView img=new ImageView(this);img.setAdjustViewBounds(true);img.setImageBitmap(bmp);
         new AlertDialog.Builder(this).setTitle(name).setView(img).setPositiveButton("بستن",(d,w)->discard()).setOnDismissListener(d->discard()).show();
       } else {
         Intent intent=new Intent(Intent.ACTION_CREATE_DOCUMENT);intent.setType("application/octet-stream");intent.addCategory(Intent.CATEGORY_OPENABLE);intent.putExtra(Intent.EXTRA_TITLE,name.replace('/','_').replace('\\','_'));startActivityForResult(intent,SAVE);
       }
     });
   });
 }
 @Override protected void onActivityResult(int request,int result,Intent data){
   super.onActivityResult(request,result,data);
   if(result!=RESULT_OK||data==null||data.getData()==null){if(request==SAVE)discard();return;}
   if(session==null)return;
   Uri uri=data.getData();
   if(request==UPLOAD){
     new AlertDialog.Builder(this).setTitle("ارسال فایل منتخب؟").setMessage("فقط همین فایل پس از تأیید رایانه ارسال می‌شود.").setNegativeButton("لغو",null).setPositiveButton("ارسال",(d,w)->run(()->{
       long size=-1;try(Cursor q=getContentResolver().query(uri,new String[]{OpenableColumns.SIZE},null,null,null)){if(q!=null&&q.moveToFirst()&&!q.isNull(0))size=q.getLong(0);}
       if(size<=0||size>Session.LIMIT)throw new IOException("Invalid size");
       try(InputStream in=getContentResolver().openInputStream(uri)){if(in==null)throw new IOException();session.upload(in,size);}
     })).show();
   }else if(request==SAVE&&cached!=null){File f=cached;run(()->{try(InputStream in=new FileInputStream(f);OutputStream out=getContentResolver().openOutputStream(uri,"w")){if(out==null)throw new IOException();Session.copy(in,out,f.length(),true);}finally{ui(this::discard);}});}
 }
 private void discard(){if(cached!=null){cached.delete();cached=null;}}
 private interface Job{void run()throws Exception;}
 private void ui(Runnable r){runOnUiThread(()->{if(!isDestroyed()&&!isFinishing())r.run();});}
 private void run(Job job){if(busy)return;busy=true;int id=epoch;status.setText("در حال ارتباط…");worker.execute(()->{
   try{job.run();ui(()->{if(epoch==id&&!isFinishing())status.setText("عملیات انجام شد.");});}
   catch(Exception e){ui(()->{if(epoch==id&&!isFinishing())status.setText("اتصال برقرار نشد یا درخواست رد شد. شبکهٔ محلی، تأیید رایانه و اعتبار QR را بررسی کنید.");});}
   finally{ui(()->{if(epoch==id)busy=false;});}
 });}
 private void closeSessions(){if(session!=null)session.close();if(pendingSession!=null)pendingSession.close();session=null;pendingSession=null;}
 @Override protected void onDestroy(){epoch++;closeSessions();worker.shutdownNow();discard();super.onDestroy();}
}
