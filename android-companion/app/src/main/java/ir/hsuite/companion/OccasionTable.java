package ir.hsuite.companion;
import android.content.Context;
import java.io.*;
import java.nio.charset.StandardCharsets;
import java.util.*;

final class OccasionTable {
 static final class Item { final String title;final boolean holiday,religious;Item(String t,boolean h,boolean r){title=t;holiday=h;religious=r;} }
 private final Map<String,List<Item>> table=new HashMap<>();
 OccasionTable(Context c){
   try(BufferedReader reader=new BufferedReader(new InputStreamReader(c.getAssets().open("calendar-occasions.tsv"),StandardCharsets.UTF_8))){
     String line;while((line=reader.readLine())!=null){
       String[] p=line.split("\\t",6);if(p.length!=6)continue;table.computeIfAbsent(p[0]+"/"+p[1]+"/"+p[2],k->new ArrayList<>()).add(new Item(p[5],p[3].equals("1"),p[4].equals("1")));
     }
   }catch(IOException ignored){}
 }
 List<Item> forDate(LocalCalendar.Date d){List<Item> list=new ArrayList<>();list.addAll(table.getOrDefault("0/"+d.month+"/"+d.day,Collections.emptyList()));list.addAll(table.getOrDefault(d.year+"/"+d.month+"/"+d.day,Collections.emptyList()));return list;}
}
