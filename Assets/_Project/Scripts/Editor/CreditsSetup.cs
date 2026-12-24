#nullable enable

using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Aurora.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Aurora.Editor
{
    /// <summary>"Aurora/Setup/F4-06 Credits": the credits (written again every time: this is their source) and the screen on Boot that shows them.</summary>
    public static class CreditsSetup
    {
        private const string BootPath = "Assets/_Project/Scenes/Boot.unity";
        private const string DefinitionPath = "Assets/_Project/Data/SO_Credits.asset";

        // The notices of the packages that end up in the player ("Third Party Notices" of each one).
        private const string Software = @"Json.NET © 2007 James Newton-King, © 2016 SaladLab, © 2019 Kalle Jillheden, © 2019 Mike Wuetherick — MIT

SmartFormat © 2011–2019 axuno gGmbH, Scott Rippey, Bernhard Millauer and other contributors — MIT

cdt2d © 2015 Mikola Lysenko — MIT

2D Tilemap Extras © 2017 CraigGraff, MahdiMahzouni; © 2018 nicovain, DreadBoy, distantcam, johnsoncodehk, janissimsons, DoctorShinobi; © 2009–2020 Eric Woroshow — MIT

TextMateLib © 2026 TextMateLib — MIT

RadeonRays, FidelityFX FSR 1 © 2021 Advanced Micro Devices, Inc. — MIT

Sobol sampler © 2023 Leonhard Gruenschloss — MIT

Roslyn and .NET libraries © .NET Foundation and Contributors — MIT

FXAA 3.11 © 2014–2015 NVIDIA Corporation. All rights reserved.

Oniguruma © 2002–2021 K.Kosako. All rights reserved.

LibTessDotNet © 2011 Silicon Graphics, Inc. — SGI Free Software License B 2.0, http://oss.sgi.com/projects/FreeB/

Clipper © 2010–2014 Angus Johnson — Boost Software License 1.0

Bullet Physics SDK — zlib License

The MIT License (MIT)

Permission is hereby granted, free of charge, to any person obtaining a copy of this software and associated documentation files (the ""Software""), to deal in the Software without restriction, including without limitation the rights to use, copy, modify, merge, publish, distribute, sublicense, and/or sell copies of the Software, and to permit persons to whom the Software is furnished to do so, subject to the following conditions:

The above copyright notice and this permission notice shall be included in all copies or substantial portions of the Software.

THE SOFTWARE IS PROVIDED ""AS IS"", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY, FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM, OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE SOFTWARE.

FXAA 3.11, NVIDIA Corporation

Redistribution and use in source and binary forms, with or without modification, are permitted provided that the following conditions are met:

• Redistributions of source code must retain the above copyright notice, this list of conditions and the following disclaimer.

• Redistributions in binary form must reproduce the above copyright notice, this list of conditions and the following disclaimer in the documentation and/or other materials provided with the distribution.

• Neither the name of NVIDIA CORPORATION nor the names of its contributors may be used to endorse or promote products derived from this software without specific prior written permission.

THIS SOFTWARE IS PROVIDED BY THE COPYRIGHT HOLDERS ""AS IS"" AND ANY EXPRESS OR IMPLIED WARRANTIES, INCLUDING, BUT NOT LIMITED TO, THE IMPLIED WARRANTIES OF MERCHANTABILITY AND FITNESS FOR A PARTICULAR PURPOSE ARE DISCLAIMED.  IN NO EVENT SHALL THE COPYRIGHT OWNER OR CONTRIBUTORS BE LIABLE FOR ANY DIRECT, INDIRECT, INCIDENTAL, SPECIAL, EXEMPLARY, OR CONSEQUENTIAL DAMAGES (INCLUDING, BUT NOT LIMITED TO, PROCUREMENT OF SUBSTITUTE GOODS OR SERVICES; LOSS OF USE, DATA, OR PROFITS; OR BUSINESS INTERRUPTION) HOWEVER CAUSED AND ON ANY THEORY OF LIABILITY, WHETHER IN CONTRACT, STRICT LIABILITY, OR TORT (INCLUDING NEGLIGENCE OR OTHERWISE) ARISING IN ANY WAY OUT OF THE USE OF THIS SOFTWARE, EVEN IF ADVISED OF THE POSSIBILITY OF SUCH DAMAGE.

Oniguruma, K.Kosako

Redistribution and use in source and binary forms, with or without modification, are permitted provided that the following conditions are met:

1. Redistributions of source code must retain the above copyright notice, this list of conditions and the following disclaimer.

2. Redistributions in binary form must reproduce the above copyright notice, this list of conditions and the following disclaimer in the documentation and/or other materials provided with the distribution.

THIS SOFTWARE IS PROVIDED BY THE AUTHOR AND CONTRIBUTORS ""AS IS"" AND ANY EXPRESS OR IMPLIED WARRANTIES, INCLUDING, BUT NOT LIMITED TO, THE IMPLIED WARRANTIES OF MERCHANTABILITY AND FITNESS FOR A PARTICULAR PURPOSE ARE DISCLAIMED. IN NO EVENT SHALL THE AUTHOR OR CONTRIBUTORS BE LIABLE FOR ANY DIRECT, INDIRECT, INCIDENTAL, SPECIAL, EXEMPLARY, OR CONSEQUENTIAL DAMAGES (INCLUDING, BUT NOT LIMITED TO, PROCUREMENT OF SUBSTITUTE GOODS OR SERVICES; LOSS OF USE, DATA, OR PROFITS; OR BUSINESS INTERRUPTION) HOWEVER CAUSED AND ON ANY THEORY OF LIABILITY, WHETHER IN CONTRACT, STRICT LIABILITY, OR TORT (INCLUDING NEGLIGENCE OR OTHERWISE) ARISING IN ANY WAY OUT OF THE USE OF THIS SOFTWARE, EVEN IF ADVISED OF THE POSSIBILITY OF SUCH DAMAGE.";

        [MenuItem("Aurora/Setup/F4-06 Credits")]
        public static void Run()
        {
            var definition = AssetDatabase.LoadAssetAtPath<CreditsDefinition>(DefinitionPath);
            if (definition == null)
            {
                definition = ScriptableObject.CreateInstance<CreditsDefinition>();
                AssetDatabase.CreateAsset(definition, DefinitionPath);
            }

            definition.Configure(new[]
            {
                Section("ui.credits.creation", new[] { "Dinis Miguel Costa" }),
                Section("ui.credits.sound", new[] { "Dinis Miguel Costa" }, "ui.credits.sound.own", "ui.credits.sound.rest"),
                Section("ui.credits.images", Array.Empty<string>(), "ui.credits.images.tool"),
                Section("ui.credits.pack", new[] { "Not Jam", "not-jam.itch.io" }, "ui.credits.pack.note"),
                Section("ui.credits.fonts", new[]
                {
                    "Limelight\n© 2011 Sorkin Type Co", "Cormorant Garamond\n© 2015 The Cormorant Project Authors"
                }, "ui.credits.fonts.note"),
                Section("ui.credits.engine", new[] { "Unity" }),
                Section("ui.game.title", new[] { "© 2026 Dinis Miguel Costa" })
            }, new[]
            {
                new CreditsDefinition.Section
                {
                    TitleKey = "ui.credits.software", Names = Array.Empty<string>(), NoteKeys = Array.Empty<string>(),
                    Legal = Software.Replace("\r\n", "\n")
                },
                // The OFL has to travel with its fonts, and a build does not carry the text files beside them.
                new CreditsDefinition.Section
                {
                    TitleKey = "ui.credits.fonts", Names = Array.Empty<string>(), NoteKeys = Array.Empty<string>(),
                    Legal = FontLicence("OFL-CormorantGaramond.txt", withTerms: false) + "\n\n" + FontLicence("OFL-Limelight.txt", withTerms: true)
                }
            });
            EditorUtility.SetDirty(definition);
            AssetDatabase.SaveAssets();

            var open = SceneManager.GetSceneByPath(BootPath);
            var wasOpen = open.isLoaded;
            var scene = wasOpen ? open : EditorSceneManager.OpenScene(BootPath, OpenSceneMode.Additive);
            var menus = Array.Find(scene.GetRootGameObjects(), o => o.name == "Menus")
                        ?? throw new InvalidOperationException("Boot has no Menus");
            DialogueSetup.GetOrAdd<CreditsScreen>(menus).Configure(definition);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            if (!wasOpen)
                EditorSceneManager.CloseScene(scene, removeScene: true);
            Debug.Log("[CreditsSetup] F4-06 set up.");
        }

        /// <summary>The file as paragraphs, so it wraps to the page: the notice of the font and, once, the terms they share.</summary>
        private static string FontLicence(string file, bool withTerms)
        {
            var paragraphs = Regex.Split(File.ReadAllText("Assets/_Project/UI/Fonts/" + file).Trim(), @"\r?\n\s*\n")
                .Select(p => Regex.Replace(Regex.Replace(p, "-{5,}", ""), @"\s+", " ").Trim())
                .Where(p => p.Length > 0);
            return string.Join("\n\n", withTerms ? paragraphs : paragraphs.Take(1));
        }

        private static CreditsDefinition.Section Section(string title, string[] names, params string[] notes) =>
            new() { TitleKey = title, Names = names, NoteKeys = notes, Legal = string.Empty };
    }
}
