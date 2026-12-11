using System;
using System.IO;
using SharpDX.D3DCompiler;

class Program
{
    static CompilationResult Compile(string text, string entry, string profile, ShaderFlags flags)
    {
        try
        {
            return ShaderBytecode.Compile(text, entry, profile, flags, EffectFlags.None);
        }
        catch
        {
            return null;
        }
    }

    static int Main(string[] args)
    {
        // mgfxc's Wine server protocol:
        // <tempSource> <entryPoint> <profile> <flags> <originalSource> <output>
        if (args.Length < 6)
        {
            Console.Error.WriteLine("usage: fxccs <source> <entry> <profile> <flags> <original> <output>");
            return 2;
        }

        string source = args[0];
        string entry = args[1];
        string profile = args[2];
        ShaderFlags flags = (ShaderFlags)int.Parse(args[3]);
        string output = args[5];

        try
        {
            string text = File.ReadAllText(source);

            CompilationResult result = Compile(text, entry, profile, flags);

            // Some Kodu shaders exceed shader model 2's 12 temp registers.
            // OpenGL desktop has no such limit, so retry those as SM3.
            if (result == null || result.HasErrors || result.Bytecode == null)
            {
                string upgraded = profile.Replace("vs_2_0", "vs_3_0").Replace("ps_2_0", "ps_3_0");
                if (upgraded != profile)
                {
                    CompilationResult retry = Compile(text, entry, upgraded, flags);
                    if (retry != null && !retry.HasErrors && retry.Bytecode != null)
                    {
                        result = retry;
                    }
                }
            }

            if (result == null)
            {
                Console.Error.WriteLine("fxccs: null CompilationResult");
                return 1;
            }

            if (result.HasErrors)
            {
                Console.Error.WriteLine(result.Message);
                return 1;
            }

            if (result.Bytecode == null)
            {
                Console.Error.WriteLine("fxccs: null Bytecode. Message=" + result.Message + " ResultCode=" + result.ResultCode);
                File.WriteAllText(output + ".src", text);
                return 1;
            }

            File.WriteAllBytes(output, result.Bytecode.Data);
            return 0;
        }
        catch (Exception e)
        {
            Console.Error.WriteLine(e.ToString());
            return 1;
        }
    }
}
