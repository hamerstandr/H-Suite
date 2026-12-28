package ir.hsuite.companion;
import java.util.Locale;
final class SearchFilter {
 static String normalize(String s){return s.toLowerCase(Locale.ROOT).replace('ي','ی').replace('ك','ک').replace("\u200c","").replace("\u200d","").replaceAll("[\\u064B-\\u065F]","").trim();}
 static boolean matches(String name,String query){String n=normalize(name);for(String part:normalize(query).split("\\s+"))if(!part.isEmpty()&&!n.contains(part))return false;return true;}
}