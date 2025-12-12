using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Runtime.CompilerServices;
using System.Windows.Controls;
using Autodesk.Revit.DB;
using Autodesk.Revit.DB.Electrical;

namespace BoqExport
{
    public partial class LengthBasedObject : RvtObjGroup
    {
        /// <summary>
        /// Initializes a new instance of the LengthBasedObject
        /// </summary>
        public override List<List<string>> GetBoq()
        {
            var outlist = new List<List<string>>();
            outlist = this.GetNotSortedParameters();
            if (outlist == null) return null;
            return outlist;
        }
        protected override List<List<string>> _GetGroupedList(List<List<string>> notSortedList)
        {
            return this.GetNotSortedParameters();
        }
    }
}