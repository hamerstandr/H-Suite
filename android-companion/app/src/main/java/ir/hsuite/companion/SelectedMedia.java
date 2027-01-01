package ir.hsuite.companion;

import java.util.ArrayList;
import java.util.List;
import java.util.Locale;

/** A projection of already-authorized files; route indices never change when filtered. */
final class SelectedMedia {
    private SelectedMedia(){}
    static boolean image(String name){
        if(name==null)return false;
        String lower=name.toLowerCase(Locale.ROOT);
        return lower.endsWith(".jpg")||lower.endsWith(".jpeg")||lower.endsWith(".png")||lower.endsWith(".webp")||lower.endsWith(".gif")||lower.endsWith(".bmp");
    }
    static List<Integer> indices(List<String> names,boolean imagesOnly){
        ArrayList<Integer> out=new ArrayList<>();
        if(names!=null)for(int i=0;i<names.size();i++)if(!imagesOnly||image(names.get(i)))out.add(i);
        return out;
    }
}