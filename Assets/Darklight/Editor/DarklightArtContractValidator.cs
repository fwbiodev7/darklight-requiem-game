using System.Text;
using UnityEditor;
using UnityEngine;

namespace Darklight.Editor
{
    /// <summary>
    /// Lists what a cast or skin is missing instead of failing on the first assert. Replaces the
    /// manual audit that used to run before every skin integration.
    /// </summary>
    public static class DarklightArtContractValidator
    {
        [MenuItem("Darklight/Validar/Contrato de arte do elenco")]
        static void VerifyCast()
        {
            var report = DarklightCastArtContract.Verify(DarklightCastArtContract.Cast());
            Debug.Log(Build("elenco aprovado", report));
        }

        [MenuItem("Darklight/Validar/Pendencias das skins da Lady")]
        static void VerifySkins()
        {
            var report = DarklightCastArtContract.Verify(DarklightCastArtContract.Skins());
            int missing = report.missing.Count;
            Debug.Log(Build($"skin {DarklightLadySkins.DisplayName(DarklightLadySkins.Sylvie)}", report) +
                      (DarklightLadySkins.Ready(DarklightLadySkins.Sylvie) ? "\nA skin está completa e pode ser selecionada."
                                    : missing == 0 ? "\nVerifique defeitos e aprovação visual antes de liberar."
                                    : $"\nFaltam {missing} sprites; a skin permanece indisponível e usa a Lady aprovada."));
        }

        [MenuItem("Darklight/Validar/Relatorio completo de arte")]
        static void VerifyAll()
        {
            Debug.Log(Build("elenco + skins", DarklightCastArtContract.VerifyAll()));
        }

        [MenuItem("Darklight/Validar/Formas e armas de Fabius")]
        static void VerifyForms()
        {
            var text = new StringBuilder("[formas] Fabius por forma e arma\n");
            foreach (var row in DarklightFormAudit.Walk()) text.AppendLine("  " + row);
            Debug.Log(text.ToString());
        }

        static string Build(string scope, DarklightCastArtContract.Report report)
        {
            var text = new StringBuilder();
            text.AppendLine($"[arte] {scope}: {report.Summary()}");
            foreach (var label in report.Requirements) text.AppendLine($"  · {label}");
            foreach (var missing in report.missing) text.AppendLine($"  FALTA {missing}");
            foreach (var defect in report.defects) text.AppendLine($"  DEFEITO {defect}");
            return text.ToString();
        }
    }
}
