package ir.hsuite.companion;

/** The only external activities allowed to keep existing remote audio alive are user-initiated SAF. */
final class DocumentFlow {
    private int request=-1,epoch=-1;
    boolean begin(int request,int epoch){
        if(pending()||(request!=11&&request!=12))return false;
        this.request=request;this.epoch=epoch;return true;
    }
    boolean finish(int request,int epoch){
        if(this.request!=request)return false;
        boolean same=this.epoch==epoch;reset();return same;
    }
    boolean pending(){return request!=-1;}
    void reset(){request=-1;epoch=-1;}
}