using Autodesk.Revit.UI;
using System.Collections.Generic;
using System.IO;

namespace Revit.Addin._2027.DatabaseLink.Families
{
    /// <summary>A family from the Families tab, handed to Revit while the mouse drags it.</summary>
    internal static class FamilyDrag
    {
        /// <summary>
        /// As if the file were dragged from Explorer: dropped into a view, Revit loads the family and starts placing it, with
        /// its own messages (the model has it already, it's from a newer Revit, it needs a host). Call it while the left
        /// mouse button is down, on Revit's main thread.
        /// </summary>
        public static void IntoRevit(string path)
        {
            try
            {
                UIApplication.DoDragDrop(new List<string> { path });
            }
            catch (Autodesk.Revit.Exceptions.ArgumentException ex) when (!File.Exists(path))
            {
                // Revit's answer for a file that isn't there any more. Anything else Revit says goes to the pane as it is.
                throw new FileNotFoundException(ex.Message, path, ex);
            }
        }
    }
}
