package ir.hsuite.companion;
import org.junit.Test;
import static org.junit.Assert.*;

public final class DownloadApprovalModeTest {
 @Test public void fullRequiresNewExplicitScopedPinnedMode(){
   String pin="A".repeat(64),other="B".repeat(64);
   assertTrue(DownloadApprovalMode.full(true,"trusted-full",true,pin,pin,1000));
   assertFalse(DownloadApprovalMode.full(true,"granular",true,pin,pin,1000));
   assertFalse(DownloadApprovalMode.full(true,null,true,pin,pin,1000));
   assertFalse(DownloadApprovalMode.full(true,"trusted-full",false,pin,pin,1000));
   assertFalse(DownloadApprovalMode.full(false,"trusted-full",true,pin,pin,1000));
   assertFalse(DownloadApprovalMode.full(true,"trusted-full",true,pin,other,1000));
   assertFalse(DownloadApprovalMode.full(true,"trusted-full",true,"",null,1000));
   assertFalse(DownloadApprovalMode.full(true,"trusted-full",true,pin,pin,0));
   assertFalse(DownloadApprovalMode.full(true,"trusted-full",true,pin,pin,900001));
 }
}
