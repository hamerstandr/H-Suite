package ir.hsuite.companion;

import org.junit.Test;
import static org.junit.Assert.*;

public class NavigationDeadlineTest {
    @Test public void newLoadRejectsOldTimerAndOldFinish(){
        NavigationDeadline d=new NavigationDeadline();long old=d.begin("https://example.org/");assertTrue(d.start("https://example.org/"));
        long fresh=d.begin("https://example.net/");assertFalse(d.expires(old));assertFalse(d.finish("https://example.org/"));
        assertTrue(d.running());assertFalse(d.finish("https://example.net/"));assertTrue(d.start("https://example.net/"));
        assertTrue(d.finish("https://example.net/"));assertFalse(d.expires(fresh));assertFalse(d.running());
    }
    @Test public void redirectKeepsOriginalBoundAndStaleFinishIsRejected(){
        NavigationDeadline d=new NavigationDeadline();long ticket=d.begin("https://example.org/");
        assertTrue(d.start("https://example.org/"));assertTrue(d.redirect("https://example.net/"));assertTrue(d.start("https://example.net/"));
        assertFalse(d.finish("https://example.org/"));assertTrue(d.expires(ticket));assertTrue(d.stopped());assertFalse(d.running());
        assertFalse(d.start("https://example.net/"));assertFalse(d.finish("https://example.net/"));
    }
    @Test public void dnsErrorBeforePageStartedCancelsTimeout(){
        NavigationDeadline d=new NavigationDeadline();long ticket=d.begin("https://example.org/");
        assertFalse(d.fail("https://unrelated.example.org/"));assertTrue(d.fail("https://example.org/"));assertFalse(d.expires(ticket));
    }
    @Test public void stopCloseAndRepeatedSameUrlHaveFreshTickets(){
        NavigationDeadline d=new NavigationDeadline();long first=d.begin("https://example.org/");d.cancel(true);
        assertFalse(d.redirect("https://example.net/"));assertFalse(d.expires(first));long next=d.begin("https://example.org/");
        assertFalse(d.expires(first));assertTrue(d.running());d.cancel(true);assertFalse(d.expires(next));
    }
    @Test public void browserCanonicalRootAndFragmentsDoNotCreateFalseTimeouts(){
        NavigationDeadline model=new NavigationDeadline();long ticket=model.begin("https://EXAMPLE.org");
        assertEquals(45000L,NavigationDeadline.TIMEOUT_MS);assertTrue(model.start("https://example.org/"));
        assertTrue(model.finish("https://example.org/"));assertFalse(model.expires(ticket));
        assertTrue(NavigationDeadline.sameDocument("https://example.org/#one","https://example.org/#two"));
        assertFalse(NavigationDeadline.sameDocument("https://example.org/?q=one","https://example.org/?q=two"));
    }
    @Test public void redirectCanFinishWithoutASecondStartCallback(){
        NavigationDeadline d=new NavigationDeadline();long ticket=d.begin("https://example.org/");
        assertTrue(d.start("https://example.org/"));assertTrue(d.redirect("https://example.net/"));
        assertTrue(d.finish("https://example.net/"));assertFalse(d.expires(ticket));
    }
}