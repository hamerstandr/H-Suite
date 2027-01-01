package ir.hsuite.companion;

import java.util.Locale;
final class RenameName {
    static String extension(String value){int dot=value.lastIndexOf('.');return dot<0?"":value.substring(dot);}
    static String stem(String value){return value.substring(0,value.length()-extension(value).length());}
    static boolean valid(String original,String name){
        if(name==null||name.length()>160||name.isEmpty()||!name.equals(name.trim())||name.startsWith(".")||name.endsWith(".")||
            !extension(original).equals(extension(name))||name.matches("(?s).*[\\p{Cntrl}<>:\"/\\\\|?*].*"))return false;
        if(name.codePoints().anyMatch(ch->Character.getType(ch)==Character.FORMAT&&ch!=0x200c))return false;
        String device=name.split("\\.",-1)[0].replaceAll("[ .]+$","").toUpperCase(Locale.ROOT);
        return !device.matches("CON|PRN|AUX|NUL|CONIN[$]|CONOUT[$]|COM[1-9¹²³]|LPT[1-9¹²³]");
    }
}
