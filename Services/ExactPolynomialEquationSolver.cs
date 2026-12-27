using System;
using System.Globalization;
using System.Numerics;
using System.Text;
using System.Text.RegularExpressions;

namespace TutorAiSystem.Services
{
    public enum PolynomialSolveStatus { Solved, NoRealRoots, Identity, Unsupported, Invalid }

    public sealed class PolynomialSolveResult
    {
        public PolynomialSolveStatus Status { get; set; }
        public string Answer { get; set; }
        public string Solution { get; set; }
        public StructuredSolution StructuredSolution { get; set; }
        public string Diagnostic { get; set; }
    }

    /// <summary>
    /// Exact, deliberately bounded solver for one-variable polynomial equations of degree <= 2.
    /// Uses rational arithmetic; unsupported syntax is rejected rather than approximated.
    /// </summary>
    public static class ExactPolynomialEquationSolver
    {
        public static PolynomialSolveResult Solve(string question)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(question))
                    return Unsupported("Пустое условие.");

                string normalized = Normalize(question);
                var relation = Regex.Matches(normalized, "=");
                if (relation.Count != 1)
                    return Unsupported("Поддерживается ровно одно уравнение.");

                int eq = normalized.IndexOf('=');
                string left = normalized.Substring(0, eq);
                string right = normalized.Substring(eq + 1);
                char variable = normalized.IndexOf('y') >= 0 && normalized.IndexOf('x') < 0 ? 'y' : 'x';

                Polynomial p = new Parser(left, variable).Parse() - new Parser(right, variable).Parse();
                int degree = p.Degree;
                if (degree < 0)
                    return new PolynomialSolveResult {
                        Status = PolynomialSolveStatus.Identity,
                        Answer = "любое действительное число",
                        Solution = "Обе части уравнения тождественно равны.",
                        StructuredSolution = BuildSolution("Уравнение является тождеством", @"x \in \mathbb{R}", "Решением является любое действительное число."),
                        Diagnostic = "Тождество подтверждено точной арифметикой."
                    };

                if (degree == 0)
                    return new PolynomialSolveResult {
                        Status = PolynomialSolveStatus.NoRealRoots,
                        Answer = "\\varnothing",
                        Solution = "Получено неверное числовое равенство.",
                        StructuredSolution = BuildSolution("Проверка уравнения", "\\varnothing", "Ненулевое число не может быть равно нулю."),
                        Diagnostic = "Ненулевой свободный член."
                    };

                if (degree == 1)
                {
                    Rational root = -p.C0 / p.C1;
                    if (!p.Evaluate(root).IsZero) return Unsupported("Не удалось подтвердить корень точной подстановкой.");
                    string answer = variable + " = " + root.ToLatex();
                    var s = new StructuredSolution { TemplateId = "exact-linear-equation", MethodName = "Точное решение линейного уравнения", FinalAnswerLatex = answer, FinalAnswerPlain = variable + " = " + root };
                    s.AddStep("Приведём уравнение к стандартному виду", "ax+b=0", p.ToLatex(variable) + "=0", "Собираем подобные слагаемые.");
                    s.AddStep("Выразим неизвестную", variable + "=-\\frac{b}{a}", variable + "=-\\frac{" + p.C0.ToLatex() + "}{" + p.C1.ToLatex() + "}=" + root.ToLatex(), "Делим обе части на ненулевой коэффициент при неизвестной.");
                    s.AddStep("Проверка", "P(" + root.ToLatex() + ")=0", "0=0", "Подстановка выполнена точно.");
                    return new PolynomialSolveResult { Status = PolynomialSolveStatus.Solved, Answer = answer, Solution = s.ToFormattedLatexString(), StructuredSolution = s, Diagnostic = "Линейное уравнение решено и корень проверен точной рациональной арифметикой." };
                }

                Rational a = p.C2, b = p.C1, c = p.C0;
                Rational d = b * b - new Rational(4, 1) * a * c;
                if (d.Sign < 0)
                    return new PolynomialSolveResult {
                        Status = PolynomialSolveStatus.NoRealRoots,
                        Answer = "\\varnothing",
                        Solution = "Дискриминант отрицателен, действительных корней нет.",
                        StructuredSolution = BuildQuadraticNoRoots(a,b,c,d),
                        Diagnostic = "Отрицательный дискриминант; действительных корней нет."
                    };

                Rational sqrtD;
                bool rationalSquare = d.TrySqrt(out sqrtD);
                string x1Latex;
                string x2Latex;
                string verificationText;
                if (rationalSquare)
                {
                    Rational x1 = (-b - sqrtD) / (new Rational(2,1) * a);
                    Rational x2 = (-b + sqrtD) / (new Rational(2,1) * a);
                    if (!p.Evaluate(x1).IsZero || !p.Evaluate(x2).IsZero)
                        return Unsupported("Кандидаты не прошли точную подстановочную проверку.");
                    x1Latex = x1.ToLatex();
                    x2Latex = x2.ToLatex();
                    verificationText = "Оба рациональных корня подставлены в исходный многочлен с точной арифметикой.";
                }
                else
                {
                    // Keep irrational roots exact. Their validity follows algebraically from
                    // the quadratic formula; no floating-point approximation is introduced.
                    string radical = "\\sqrt{" + d.ToLatex() + "}";
                    x1Latex = "\\frac{-(" + b.ToLatex() + ")-" + radical + "}{2\\cdot " + a.ToLatex() + "}";
                    x2Latex = "\\frac{-(" + b.ToLatex() + ")+" + radical + "}{2\\cdot " + a.ToLatex() + "}";
                    verificationText = "Точная проверка по тождеству квадратной формулы: при D=b^2-4ac выражения (-b±√D)/(2a) обращают ax²+bx+c в ноль.";
                }

                string roots = x1Latex == x2Latex ? variable + " = " + x1Latex
                    : variable + "_1 = " + x1Latex + ",\\quad " + variable + "_2 = " + x2Latex;
                var sol = new StructuredSolution { TemplateId = "exact-quadratic-equation", MethodName = "Решение квадратного уравнения через дискриминант", FinalAnswerLatex = roots, FinalAnswerPlain = roots };
                sol.AddStep("Приведём к стандартному виду", "ax^2+bx+c=0", p.ToLatex(variable) + "=0", "Коэффициенты получены точным раскрытием скобок и приведением подобных.");
                sol.AddStep("Вычислим дискриминант", "D=b^2-4ac", "D=(" + b.ToLatex() + ")^2-4\\cdot " + a.ToLatex() + "\\cdot " + c.ToLatex() + "=" + d.ToLatex(), "Используем формулу дискриминанта.");
                sol.AddStep("Найдём корни", "x_{1,2}=\\frac{-b\\pm\\sqrt D}{2a}", "x_1=" + x1Latex + ";\\quad x_2=" + x2Latex, rationalSquare ? "Корни получены в точном рациональном виде." : "Корни оставлены в точном радикальном виде без округления.");
                sol.AddStep("Проверим корни", "P(x_1)=P(x_2)=0", verificationText, "Проверка основана на точных алгебраических тождествах, а не на численном приближении.");
                return new PolynomialSolveResult { Status = PolynomialSolveStatus.Solved, Answer = roots, Solution = sol.ToFormattedLatexString(), StructuredSolution = sol, Diagnostic = rationalSquare ? "Квадратное уравнение решено точной рациональной арифметикой." : "Квадратное уравнение решено в точном радикальном виде по формуле корней." };
            }
            catch (NotSupportedException ex) { return Unsupported(ex.Message); }
            catch (Exception ex) { return new PolynomialSolveResult { Status = PolynomialSolveStatus.Invalid, Diagnostic = "Ошибка разбора: " + ex.Message }; }
        }

        private static string Normalize(string q)
        {
            string s = q.Replace("−", "-").Replace("–", "-").Replace("×", "*").Replace("·", "*");
            s = s.Replace(@"\(", "").Replace(@"\)", "").Replace(@"\[", "").Replace(@"\]", "");
            s = Regex.Replace(s, @"\\(?:left|right|displaystyle|,|;|!|quad|qquad)", "");
            s = s.Replace("$", "").Replace("{", "(").Replace("}", ")").Replace(" ", "").Replace(":", "").Replace(";", "");
            s = Regex.Replace(s, @"\^\((\d+)\)", "^$1");
            s = Regex.Replace(s, @"(?i)^(решите|найдите|решить|уравнение|решитеуравнение)+", "");
            s = s.Replace(@"\cdot", "*").Replace(@"\times", "*");
            if (s.Contains(@"\frac") || s.Contains(@"\sqrt") || s.Contains(@"\begin"))
                throw new NotSupportedException("Дроби и корни в LaTeX требуют отдельного парсера; выражение не будет интерпретировано приблизительно.");
            return s;
        }

        private static PolynomialSolveResult Unsupported(string message)
        {
            return new PolynomialSolveResult { Status = PolynomialSolveStatus.Unsupported, Diagnostic = message };
        }

        private static StructuredSolution BuildSolution(string title, string answer, string explanation)
        {
            var s = new StructuredSolution { TemplateId = "exact-polynomial-equation", MethodName = "Точное алгебраическое решение", FinalAnswerLatex = answer, FinalAnswerPlain = answer };
            s.AddStep(title, "P(x)=0", "P(x)=0", explanation);
            return s;
        }

        private static StructuredSolution BuildQuadraticNoRoots(Rational a, Rational b, Rational c, Rational d)
        {
            var s = new StructuredSolution { TemplateId = "exact-quadratic-no-real-roots", MethodName = "Дискриминант", FinalAnswerLatex = "\\varnothing", FinalAnswerPlain = "нет действительных корней" };
            s.AddStep("Приведём к стандартному виду", "ax^2+bx+c=0", a.ToLatex()+"x^2+"+b.ToLatex()+"x+"+c.ToLatex()+"=0");
            s.AddStep("Вычислим дискриминант", "D=b^2-4ac", "D="+d.ToLatex());
            s.AddStep("Сделаем вывод", "D<0", "\\varnothing", "При отрицательном дискриминанте действительных корней нет.");
            return s;
        }

        private sealed class Polynomial
        {
            public Rational C0, C1, C2;
            public int Degree { get { if (!C2.IsZero) return 2; if (!C1.IsZero) return 1; if (!C0.IsZero) return 0; return -1; } }
            public Polynomial(Rational c0, Rational c1, Rational c2) { C0=c0; C1=c1; C2=c2; }
            public static Polynomial operator +(Polynomial x, Polynomial y) { return new Polynomial(x.C0+y.C0,x.C1+y.C1,x.C2+y.C2); }
            public static Polynomial operator -(Polynomial x, Polynomial y) { return new Polynomial(x.C0-y.C0,x.C1-y.C1,x.C2-y.C2); }
            public static Polynomial operator *(Polynomial x, Polynomial y)
            {
                Rational[] z = {x.C0*y.C0, x.C0*y.C1+x.C1*y.C0, x.C0*y.C2+x.C1*y.C1+x.C2*y.C0, x.C1*y.C2+x.C2*y.C1, x.C2*y.C2};
                if (!z[3].IsZero || !z[4].IsZero) throw new NotSupportedException("Степень уравнения выше второй.");
                return new Polynomial(z[0],z[1],z[2]);
            }
            public Polynomial Divide(Rational n) { if(n.IsZero) throw new NotSupportedException("Деление на ноль."); return new Polynomial(C0/n,C1/n,C2/n); }
            public Rational Evaluate(Rational x) { return C0+C1*x+C2*x*x; }
            public string ToLatex(char v) { var parts=new StringBuilder(); if(!C2.IsZero) parts.Append(C2.ToLatex()+" "+v+"^2"); if(!C1.IsZero) { if(parts.Length>0 && C1.Sign>0) parts.Append("+"); parts.Append(C1.ToLatex()+" "+v); } if(!C0.IsZero || parts.Length==0) { if(parts.Length>0 && C0.Sign>0) parts.Append("+"); parts.Append(C0.ToLatex()); } return parts.ToString(); }
        }

        private sealed class Parser
        {
            private readonly string s; private readonly char variable; private int i;
            public Parser(string text, char v) { s=text; variable=v; }
            public Polynomial Parse() { var p=Expression(); if(i!=s.Length) throw new NotSupportedException("Неподдерживаемый символ: "+s[i]); return p; }
            private Polynomial Expression() { var x=Term(); while(i<s.Length && (s[i]=='+'||s[i]=='-')) { char op=s[i++]; var y=Term(); x=op=='+'?x+y:x-y; } return x; }
            private Polynomial Term()
            {
                var x=Unary();
                while(i<s.Length)
                {
                    if(s[i]=='*') { i++; x=x*Unary(); }
                    else if(s[i]=='/') { i++; var y=Unary(); if(y.Degree>0) throw new NotSupportedException("Деление на выражение с переменной не поддерживается."); x=x.Divide(y.C0); }
                    else if(char.IsDigit(s[i]) || s[i]=='(' || s[i]==variable) x=x*Unary();
                    else break;
                }
                return x;
            }
            private Polynomial Unary() { if(i<s.Length && s[i]=='+') { i++; return Unary(); } if(i<s.Length && s[i]=='-') { i++; return new Polynomial(new Rational(-1,1),new Rational(0,1),new Rational(0,1))*Unary(); } return Power(); }
            private Polynomial Power()
            {
                var x=Primary();
                if(i<s.Length && s[i]=='^') { i++; if(i>=s.Length || !char.IsDigit(s[i])) throw new NotSupportedException("Степень должна быть целым числом 0, 1 или 2."); int n=s[i++]-'0'; if(n>2) throw new NotSupportedException("Поддерживается степень не выше второй."); var one=new Polynomial(new Rational(1,1),new Rational(0,1),new Rational(0,1)); var r=one; for(int k=0;k<n;k++) r=r*x; return r; }
                return x;
            }
            private Polynomial Primary()
            {
                if(i>=s.Length) throw new NotSupportedException("Неожиданный конец выражения.");
                if(s[i]=='(') { i++; var x=Expression(); if(i>=s.Length||s[i]!=')') throw new NotSupportedException("Не закрыта скобка."); i++; return x; }
                if(s[i]==variable) { i++; return new Polynomial(new Rational(0,1),new Rational(1,1),new Rational(0,1)); }
                int start=i; while(i<s.Length && (char.IsDigit(s[i])||s[i]=='.'||s[i]==',')) i++;
                if(start==i) throw new NotSupportedException("Ожидалось число, переменная или скобка.");
                return new Polynomial(Rational.Parse(s.Substring(start,i-start)),new Rational(0,1),new Rational(0,1));
            }
        }

        private struct Rational : IEquatable<Rational>
        {
            public readonly BigInteger N, D;
            public Rational(BigInteger n, BigInteger d)
            {
                if(d.IsZero) throw new DivideByZeroException();
                if(d.Sign<0) { n=-n; d=-d; }
                BigInteger g=BigInteger.GreatestCommonDivisor(BigInteger.Abs(n),d);
                N=n/g; D=d/g;
            }
            public bool IsZero { get { return N.IsZero; } }
            public int Sign { get { return N.Sign; } }
            public static Rational operator -(Rational a) { return new Rational(-a.N,a.D); }
            public static Rational operator +(Rational a,Rational b) { return new Rational(a.N*b.D+b.N*a.D,a.D*b.D); }
            public static Rational operator -(Rational a,Rational b) { return new Rational(a.N*b.D-b.N*a.D,a.D*b.D); }
            public static Rational operator *(Rational a,Rational b) { return new Rational(a.N*b.N,a.D*b.D); }
            public static Rational operator /(Rational a,Rational b) { return new Rational(a.N*b.D,a.D*b.N); }
            public bool Equals(Rational x) { return N==x.N && D==x.D; }
            public override bool Equals(object o) { return o is Rational && Equals((Rational)o); }
            public override int GetHashCode() { return N.GetHashCode()^D.GetHashCode(); }
            public static Rational Parse(string s)
            {
                s=s.Replace(',','.');
                int k=s.IndexOf('.');
                if(k<0) return new Rational(BigInteger.Parse(s,CultureInfo.InvariantCulture),1);
                int digits=s.Length-k-1; string n=s.Remove(k,1);
                return new Rational(BigInteger.Parse(n,CultureInfo.InvariantCulture),BigInteger.Pow(10,digits));
            }
            public bool TrySqrt(out Rational r)
            {
                BigInteger n=IntegerSqrt(N), d=IntegerSqrt(D);
                if(n*n==N && d*d==D) { r=new Rational(n,d); return true; }
                r=new Rational(0,1); return false;
            }
            private static BigInteger IntegerSqrt(BigInteger n)
            {
                if(n.Sign<0) throw new ArgumentOutOfRangeException("n");
                if(n<2) return n;
                BigInteger x=n, y=(x+1)>>1;
                while(y<x) { x=y; y=(x+n/x)>>1; }
                return x;
            }
            public override string ToString() { return D.IsOne ? N.ToString() : N.ToString()+"/"+D.ToString(); }
            public string ToLatex() { return D.IsOne ? N.ToString() : "\\frac{"+N+"}{"+D+"}"; }
        }
    }
}
