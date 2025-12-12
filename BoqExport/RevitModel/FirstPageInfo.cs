using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using BoqExport.ViewModel; // For MainWindowViewModel
using Wpf_MainWindow;
namespace BoqExport.FirstPageInfo
{
    internal class FirstPageInfo
    {
        public Document Doc { get; set; }
        public string BoqNumber { get; set; }
        public string ProjectString { get; set; }
        public string ShopName { get; set; }
        public string RevisionDate { get; set; }
        public string RevisionNumberOnPage { get; set; }
        public string RevisionDescription { get; set; }
        public string RevisionIssuedBy { get; set; }


        public FirstPageInfo(Document doc, string RevSeqNum, string RevOnPage, string _boqNumber)
        {
            Doc = doc;
            BoqNumber = _boqNumber;

            try
            {
                int revSeqNumInteger = Int32.Parse(RevSeqNum);
            }
            catch (Exception ex)
            {
                throw new Exception($"Sequence number '{RevSeqNum}' is not integer", ex);
            }

            ProjectString = _getProjectname();
            ShopName = doc.ProjectInformation.LookupParameter("TSLA_Shop")
                ?.AsString()
                ?? throw new ArgumentException("TSLA_Shop parameter not found");

            Revision RvtRev = (Revision)new FilteredElementCollector(doc)
                .OfClass(typeof(Revision))
                .Cast<Revision>()
                .Where(i => i.SequenceNumber == Int32.Parse(RevSeqNum)).First();

            RevisionDate = RvtRev.RevisionDate.ToString();
            RevisionNumberOnPage = RevOnPage;
            RevisionDescription = RvtRev.Description;
            RevisionIssuedBy = RvtRev.IssuedBy;
        }

        private string _getProjectname()
        {
            Document doc = this.Doc;
            Parameter ProjectDiscipline = doc.ProjectInformation.LookupParameter("TSLA_ProjectDiscipline");
            if (ProjectDiscipline is null)
            {
                throw new ArgumentException($"TSLA_ProjectDiscipline parameter not found");
            }

            string ProjectDisciplineString = ProjectDiscipline.AsString();
            string ProjectAdress = doc.ProjectInformation.Address;
            string ProjectStatus = doc.ProjectInformation.Status;
            string resutlString = $"{ProjectDisciplineString}. {ProjectAdress}. {ProjectStatus}";

            return resutlString;
        }

    }
}
