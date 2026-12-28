package ir.hsuite.companion;
import java.util.function.Consumer;
final class UiRecovery {
 static void render(Runnable rich,Runnable safe,Consumer<RuntimeException> report){
   try{rich.run();}
   catch(RuntimeException e){report.accept(e);safe.run();}
 }
}