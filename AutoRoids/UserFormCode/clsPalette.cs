using Autodesk.AutoCAD.Runtime;
using Autodesk.AutoCAD.Windows;
using AutoRoids.UserForm;
using AutoRoids.UserFormCode;
using System;
using System.Drawing;

[assembly: CommandClass(typeof(clsPalette))]

namespace AutoRoids.UserFormCode
{
    public class clsPalette
    {
        private static PaletteSet _ps = null;
        private string strCurrentPalette = string.Empty;

        private const int intWidth = 220;
        private const int intHeight = 200;

        [CommandMethod("AutoRoids")]
        // Creates or reveals the AutoRoids palette set and adds the game and project views.
        public void ShowWPFPalette()
        {
            if (_ps == null)
            {
                // Create the palette set
                clsReg clsReg = new clsReg();
                _ps = new PaletteSet("AutoRoids", new Guid(clsReg.GetAutoRoids()))
                {
                    DockEnabled = DockSides.Right | DockSides.Left,
                    Style = Autodesk.AutoCAD.Windows.PaletteSetStyles.ShowPropertiesMenu
                            | Autodesk.AutoCAD.Windows.PaletteSetStyles.ShowAutoHideButton
                            | Autodesk.AutoCAD.Windows.PaletteSetStyles.ShowCloseButton
                            | Autodesk.AutoCAD.Windows.PaletteSetStyles.Snappable,
                    MinimumSize = new Size(intWidth, intHeight),
                    KeepFocus = true,
                    Visible = true
                };

                ucAutoRoids ucAutoRoids = new ucAutoRoids();
                ucAI ucAI = new ucAI();
                ucUFORespawn ucUFORespawn = new ucUFORespawn(ucAutoRoids);
                ucSounds ucSounds = new ucSounds();

                _ps.AddVisual("Options", ucAutoRoids);             
                _ps.AddVisual("Sounds", ucSounds);
                _ps.AddVisual("AI", ucAI);
                _ps.AddVisual("UFO", ucUFORespawn);

                _ps.RecalculateDockSiteLayout();

                _ps.StateChanged += new PaletteSetStateEventHandler(PaletteSet_StateChanged);

                _ps.PaletteActivated += _ps_PaletteActivated;
            }

            _ps.KeepFocus = true;
            _ps.Visible = true;
        }

        // Records the name of the palette that was activated.
        private void _ps_PaletteActivated(object sender, PaletteActivatedEventArgs e)
        {
            strCurrentPalette = e.Activated.Name;
        }

        // Handles palette state changes; showing the palette currently requires no extra action.
        private void PaletteSet_StateChanged(object sender, PaletteSetStateEventArgs e)
        {
            if (e.NewState == StateEventIndex.Show)
            {
            }
        }
    }
}