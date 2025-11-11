using System.Windows.Forms;

namespace CampusQ.MVP.Views
{
 public interface IMainView
 {
 void ShowMessage(string text, string caption, MessageBoxIcon icon);
 void AddToQueue(string name, int yearLevel, string purpose, string service);
 }
}