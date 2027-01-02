using System;
using System.Collections.Generic;
using System.Globalization;

namespace Triforge.Api;

/// <summary>The color formulas of <see cref="EntityMaterial.Shader"/>: arithmetic only, 512 characters at most, no code is run.</summary>
public static class EntityShader
{
    private readonly record struct Input(double R,double G,double B,double T);
    private delegate double Expr(Input p);
    private sealed record Program(Expr R,Expr G,Expr B);
    private static readonly Dictionary<string,(Program Code,string Error)> Cache=new();
    /// <summary>What is wrong in a formula, in words; null: nothing.</summary>
    public static string Problem(string source) => Read(source).Error;
    private static (Program Code,string Error) Read(string source)
    {
        if(string.IsNullOrWhiteSpace(source))return (null,null);
        if(source.Length>512)return (null,"Shader must be at most 512 characters.");
        lock(Cache)
        {
            if(Cache.TryGetValue(source,out var found))return found;
            (Program Code,string Error) result;
            try{result=(new Parser(source).Parse(),null);}
            catch(FormatException e){result=(null,e.Message);}
            if(Cache.Count>=128)Cache.Clear();
            return Cache[source]=result;
        }
    }
    internal static uint Apply(string source,uint rgba,int phase)
    {
        if(rgba>>24==0||Read(source).Code is not {} code)return rgba;
        var p=new Input((rgba&255)/255.0,(rgba>>8&255)/255.0,(rgba>>16&255)/255.0,phase/16.0);
        static uint Q(double v)=>(uint)Math.Round(Math.Clamp(double.IsFinite(v)?v:0,0,1)*255);
        return rgba&0xff000000u|Q(code.R(p))|Q(code.G(p))<<8|Q(code.B(p))<<16;
    }
    private sealed class Parser
    {
        private readonly string s; private int i,n;
        internal Parser(string source)=>s=source;
        private void Space(){while(i<s.Length&&char.IsWhiteSpace(s[i]))i++;}
        private bool Eat(char c){Space();if(i>=s.Length||s[i]!=c)return false;i++;return true;}
        private void Need(char c){if(!Eat(c))throw Error($"Expected '{c}'");}
        private FormatException Error(string message)=>new($"{message} at character {i+1}.");
        private string Name(){Space();int start=i;while(i<s.Length&&(char.IsLetter(s[i])||char.IsDigit(s[i])||s[i]=='_'))i++;return s[start..i];}
        internal Program Parse()
        {
            string word=Name();if(word=="return")word=Name();
            if(word is not ("rgb" or "vec3" or "float3"))throw Error("Use rgb(red, green, blue)");
            Need('(');var r=Sum(0);Need(',');var g=Sum(0);Need(',');var b=Sum(0);Need(')');Eat(';');Space();
            if(i!=s.Length)throw Error("Unexpected text");return new(r,g,b);
        }
        private void Bound(int depth){if(depth>16||++n>128)throw Error("Expression is too complex");}
        private Expr Sum(int depth)
        {
            Expr a=Product(depth);
            while(true){if(Eat('+')){var left=a;var right=Product(depth);a=p=>left(p)+right(p);}
                else if(Eat('-')){var left=a;var right=Product(depth);a=p=>left(p)-right(p);}else return a;}
        }
        private Expr Product(int depth)
        {
            Expr a=Atom(depth);
            while(true){if(Eat('*')){var left=a;var right=Atom(depth);a=p=>left(p)*right(p);}
                else if(Eat('/')){var left=a;var right=Atom(depth);a=p=>{double v=right(p);return Math.Abs(v)<1e-9?0:left(p)/v;};}else return a;}
        }
        private Expr Atom(int depth)
        {
            Bound(depth);
            if(Eat('-')){var child=Atom(depth+1);return p=>-child(p);}
            if(Eat('(')){var child=Sum(depth+1);Need(')');return child;}
            Space();if(i>=s.Length)throw Error("Expected a value");
            if(char.IsDigit(s[i])||s[i]=='.')
            {
                int start=i;while(i<s.Length&&(char.IsDigit(s[i])||s[i]=='.'))i++;
                if(!double.TryParse(s[start..i],NumberStyles.AllowDecimalPoint,CultureInfo.InvariantCulture,out double d)||!double.IsFinite(d))throw Error("Invalid number");
                return _=>d;
            }
            string id=Name();
            if(id=="r")return p=>p.R;if(id=="g")return p=>p.G;if(id=="b")return p=>p.B;
            if(id=="time"||id=="t")return p=>p.T;if(id=="pi")return _=>Math.PI;
            if(id is not ("sin" or "cos" or "abs" or "min" or "max" or "clamp" or "mix"))throw Error("Unknown variable or function");
            Need('(');var a=Sum(depth+1);
            if(id is "sin" or "cos" or "abs")
            {Need(')');return id switch{"sin"=>p=>Math.Sin(a(p)),"cos"=>p=>Math.Cos(a(p)),_=>p=>Math.Abs(a(p))};}
            Need(',');var b=Sum(depth+1);
            if(id is "min" or "max"){Need(')');return id=="min"?p=>Math.Min(a(p),b(p)):p=>Math.Max(a(p),b(p));}
            Need(',');var c=Sum(depth+1);Need(')');
            return id=="mix"?p=>a(p)+(b(p)-a(p))*c(p):p=>{double low=b(p),high=c(p);return Math.Clamp(a(p),Math.Min(low,high),Math.Max(low,high));};
        }
    }
}
