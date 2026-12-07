using System;
using System.Diagnostics;
using System.IO;
using System.Windows.Forms;
internal static class ForgeDesktop {
 [STAThread] static void Main() {
  try {
   string root=AppDomain.CurrentDomain.BaseDirectory;
   string python=Path.Combine(root,"runtime","pythonw.exe");
   string script=Path.Combine(root,"ArtStudio","sprite_studio","desktop_app.py");
   if(!File.Exists(python)||!File.Exists(script)) throw new Exception("Extraia o ZIP completo. Nao execute de dentro do arquivo compactado.");
   var p=new ProcessStartInfo(python, "\""+script+"\"");p.WorkingDirectory=root;p.UseShellExecute=false;p.CreateNoWindow=true;
   Process.Start(p);
  } catch(Exception ex) { MessageBox.Show(ex.Message,"DARKLIGHT FORGE",MessageBoxButtons.OK,MessageBoxIcon.Error); }
 }
}
