;; 50-Drawing.lsp - tests of the bench: what the host reads of AutoCAD and keeps in a drawing
;; Copyright (C) 2026  Samuel Martineau, GNU General Public License v3
;;
;;  Loaded by Installer\Console\Bench.lsp. The drawing is the copy of a template of the
;;  bundle that Run.ps1 opens in the Core Console (or the one given with -Drawing), never
;;  saved: a test may change it.

(Bench:Test "Drawing" "The hatch patterns and linetypes of the support path"
            '(lambda (/ pats lins)
               (if (not Remote>>Agl:SupportDefs)
                 (Bench:Skip "Remote\\Agl-Sub.lsp did not load")
               )
               (setq pats (Remote>>Agl:SupportDefs "pat")
                     lins (Remote>>Agl:SupportDefs "lin")
               )
               (Bench:True (member "ANSI31" pats) "ANSI31 among the patterns (acad.pat)")
               (Bench:True (member "DASHED" lins) "DASHED among the linetypes (acad.lin)")
               (Bench:Equal pats (acad_strlsort pats) "the patterns sorted")
             )
)

(Bench:Test "Drawing" "The data AggioCad keeps in a drawing"
            '(lambda ()
               (if (not Agl:DwgDataPut)
                 (Bench:Skip "the startup did not define Agl:DwgDataPut")
               )
               (Bench:Equal (Agl:DwgDataPut "BenchKey" "Value") "Value" "Agl:DwgDataPut")
               (Bench:Equal (Agl:DwgData "BenchKey") "Value" "Agl:DwgData after a put")
               (Agl:DwgDataPut "BenchKey" nil)
               (Bench:Equal (Agl:DwgData "BenchKey") nil "Agl:DwgData after a put of nil")
             )
)
