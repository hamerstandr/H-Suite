package ir.hsuite.companion;
/** Navigation and connection confirmation without silently granting a new session. */
final class SessionHealth {
 enum Result { OK, UNREACHABLE, ENDED, SECURITY }
 enum Back { DASHBOARD, BACKGROUND, FINISH }
 static Back back(boolean hasSession,boolean dashboard,boolean playing){
   if(hasSession&&!dashboard)return Back.DASHBOARD;
   return hasSession||playing?Back.BACKGROUND:Back.FINISH;
 }
 static boolean connected(Result result){return result==Result.OK;}
 static Result http(int status){
   if(status==200)return Result.OK;
   if(status==401||status==403)return Result.ENDED;
   return Result.UNREACHABLE;
 }
}
