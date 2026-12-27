using System;

// Bu klasor UnityEngine'e bagli degildir: ayni fizik kodu Unity disinda da calisip test edilir.
namespace Unity.IL2CPP.CompilerServices
{
    public enum Option { NullChecks = 1, ArrayBoundsChecks = 2, DivideByZeroChecks = 3 }

    [AttributeUsage(AttributeTargets.Struct | AttributeTargets.Class | AttributeTargets.Method | AttributeTargets.Property, Inherited = false, AllowMultiple = true)]
    public class Il2CppSetOptionAttribute : Attribute
    {
        public Option Option { get; private set; }
        public object Value { get; private set; }
        public Il2CppSetOptionAttribute(Option option, object value) { Option = option; Value = value; }
    }
}

namespace Ceyobeam.Cekirdek
{
    public struct V3
    {
        public double x, y, z;
        public V3(double x, double y, double z) { this.x = x; this.y = y; this.z = z; }
        public static V3 operator +(V3 a, V3 b) { return new V3(a.x + b.x, a.y + b.y, a.z + b.z); }
        public static V3 operator -(V3 a, V3 b) { return new V3(a.x - b.x, a.y - b.y, a.z - b.z); }
        public static V3 operator -(V3 a) { return new V3(-a.x, -a.y, -a.z); }
        public static V3 operator *(V3 a, double s) { return new V3(a.x * s, a.y * s, a.z * s); }
        public static double Dot(V3 a, V3 b) { return a.x * b.x + a.y * b.y + a.z * b.z; }
        public static V3 Cross(V3 a, V3 b) { return new V3(a.y * b.z - a.z * b.y, a.z * b.x - a.x * b.z, a.x * b.y - a.y * b.x); }
        public double Len { get { return Math.Sqrt(x * x + y * y + z * z); } }
        public V3 Norm { get { double l = Len; return l > 1e-12 ? new V3(x / l, y / l, z / l) : new V3(0, 0, 0); } }
    }

    public static class M
    {
        public static bool Sayi(double v) { return !double.IsNaN(v) && !double.IsInfinity(v); }
        public static double Clamp(double v, double a, double b) { return v < a ? a : (v > b ? b : v); }
        public static double Clamp01(double v) { return v < 0 ? 0 : (v > 1 ? 1 : v); }
        public static double Smooth(double a, double b, double x) { double t = Clamp01((x - a) / (b - a)); return t * t * (3 - 2 * t); }
        public static double Move(double v, double hedef, double adim) { return v < hedef ? Math.Min(v + adim, hedef) : Math.Max(v - adim, hedef); }
    }

    public enum OlayTur { Carpma, CamCatladi, CamKirildi, FarKirildi, ParcaKoptu, TekerKoptu, LastikPatladi, DirekKirildi, MotorBozuldu, KilitAcildi, CamDokuldu, Sarkti, Bolundu, PistonPatladi, PistonEridi, PistonEzildi, ContaYandi, ZincirKoptu, MotorKilitlendi, SaftKoptu, AksKoptu, DorseKoptu }

    public struct Olay
    {
        public OlayTur tur;
        public int id;
        public V3 yer, hiz;
        public double guc;
    }
}
