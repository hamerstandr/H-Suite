package ir.hsuite.companion;
import org.junit.Test;
import java.util.Arrays;
import java.util.List;
import static org.junit.Assert.*;
public final class SelectedMediaTest {
 @Test public void filteringDoesNotRenumberAuthorizedFileRoutes(){
   List<String> selected=Arrays.asList("note.txt","photo.JPG","document.PDF","تصویر.webp","music.mp3","clip.png.exe","pic.Gif");
   assertEquals(Arrays.asList(1,3,6),SelectedMedia.indices(selected,true));
   assertEquals(Arrays.asList(0,1,2,3,4,5,6),SelectedMedia.indices(selected,false));
   assertTrue(SelectedMedia.indices(List.of(),true).isEmpty());
   assertFalse(SelectedMedia.image(null));
   assertFalse(SelectedMedia.image("photo.svg"));
 }
}