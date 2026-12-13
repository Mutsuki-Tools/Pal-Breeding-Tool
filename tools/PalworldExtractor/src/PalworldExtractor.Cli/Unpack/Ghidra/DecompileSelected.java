// 只反組譯指定函式並各自寫成 <位址>.c（可行性報告 §6.2；由 PalworldExtractor unpack 指令呼叫）。
// 參數：<輸出目錄> <位址1> [<位址2> ...]
// @category PalworldExtractor
import java.io.File;
import java.io.PrintWriter;
import ghidra.app.cmd.function.CreateFunctionCmd;
import ghidra.app.decompiler.DecompInterface;
import ghidra.app.decompiler.DecompileResults;
import ghidra.app.script.GhidraScript;
import ghidra.program.model.address.Address;
import ghidra.program.model.listing.Function;

public class DecompileSelected extends GhidraScript {
    @Override
    protected void run() throws Exception {
        String[] args = getScriptArgs();
        File outDir = new File(args[0]);
        outDir.mkdirs();
        DecompInterface ifc = new DecompInterface();
        if (!ifc.openProgram(currentProgram)) {
            throw new RuntimeException("Decompiler failed to start: " + ifc.getLastMessage());
        }
        for (int i = 1; i < args.length; i++) {
            Address addr = toAddr(args[i]);
            disassemble(addr);                                  // 匯入時的函式本體只有 1 byte，先反組譯
            Function f = getFunctionAt(addr);
            if (f == null) f = createFunction(addr, null);
            if (f == null) { println(args[i] + ": no function"); continue; }
            CreateFunctionCmd.fixupFunctionBody(currentProgram, f, monitor);  // 修正函式範圍
            DecompileResults res = ifc.decompileFunction(f, 120, monitor);
            if (res == null || !res.decompileCompleted()) {
                println(args[i] + ": failed " + (res == null ? "" : res.getErrorMessage()));
                continue;
            }
            try (PrintWriter w = new PrintWriter(new File(outDir, args[i] + ".c"), "UTF-8")) {
                w.print(res.getDecompiledFunction().getC());
            }
        }
        ifc.dispose();
    }
}
