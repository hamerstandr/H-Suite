package ir.hsuite.companion;
import org.junit.Test;
import static org.junit.Assert.*;
public final class RenameNameTest {
    @Test public void preservesFileTypeAndSupportsPersian(){
        assertEquals(".txt",RenameName.extension("a.txt"));
        assertEquals("a",RenameName.stem("a.txt"));
        assertTrue(RenameName.valid("a.txt","نام‌جدید.txt"));
        assertTrue(RenameName.valid("a.txt","new-name.txt"));
        assertTrue(RenameName.valid("file","new-file"));
    }
    @Test public void rejectsInvalidAndReservedNames(){
        for(String invalid:new String[]{"../file.txt","C:\\file.txt","file.txt:stream","file.exe","CON.txt","COM¹.txt","lpt3.txt","NUL.txt","file.txt ",".hidden.txt","a?b.txt","a\u202eb.txt","file.txt.", "file.txt\n"," file.txt","a/b.txt"})
            assertFalse(invalid,RenameName.valid("original.txt",invalid));
    }
}
