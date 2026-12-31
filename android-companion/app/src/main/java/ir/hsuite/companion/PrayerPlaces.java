package ir.hsuite.companion;

import java.io.*;
import java.nio.charset.StandardCharsets;
import java.text.Normalizer;
import java.time.ZoneId;
import java.util.*;

/** Small offline gazetteer: GeoNames CC BY 4.0, selected and adapted for prayer settings. */
final class PrayerPlaces {
 private PrayerPlaces(){}
 static final class Place {
  final String id, country, ascii, countryLabel, search; final PrayerTimes.City city;
  Place(String id,String name,String ascii,double lat,double lon,String zone,String country){
   this.id=id;this.country=country;this.ascii=ascii;countryLabel=new Locale("",country).getDisplayCountry(Locale.forLanguageTag("fa"));
   city=new PrayerTimes.City(name,lat,lon,ZoneId.of(zone));search=normalize(name+" "+ascii+" "+country+" "+countryLabel+" "+new Locale("",country).getDisplayCountry(Locale.ENGLISH));
  }
  String label(){return city.name+(city.name.equals(ascii)?"":" / "+ascii)+" • "+countryLabel;}
 }
 static String normalize(String s){return Normalizer.normalize(s,Normalizer.Form.NFKD).replaceAll("\\p{M}+","").replace('ي','ی').replace('ى','ی').replace('ك','ک').replace('ة','ه').replace('\u200c',' ').toLowerCase(Locale.ROOT).trim();}
 static List<Place> read(InputStream stream)throws IOException{
  List<Place> out=new ArrayList<>();Set<String> ids=new HashSet<>();
  try(BufferedReader reader=new BufferedReader(new InputStreamReader(stream,StandardCharsets.UTF_8))){String line;while((line=reader.readLine())!=null){
    String[] c=line.split("\\t",-1);if(c.length!=7||!ids.add(c[0])||!c[6].matches("[A-Z]{2}"))continue;
    try{out.add(new Place(c[0],c[1],c[2],Double.parseDouble(c[3]),Double.parseDouble(c[4]),c[5],c[6]));}catch(RuntimeException ignored){/* Unavailable zone on an old device: omit invalid row. */}
  }}return Collections.unmodifiableList(out);
 }
 static List<Place> find(List<Place> entries,boolean iran,String query,int cap){
   String text=normalize(query);List<Place> out=new ArrayList<>();if(cap<=0)return out;
   for(Place p:entries){if(iran!=p.country.equals("IR"))continue;boolean match=true;for(String word:text.split("\\s+"))if(!p.search.contains(word)){match=false;break;}if(match){out.add(p);if(out.size()==cap)break;}}
   return out;
 }
}
