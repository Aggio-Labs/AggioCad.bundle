;; 10-Startup.lsp - tests of the bench: the startup of AggioCad (AggioCad.mnl)
;; Copyright (C) 2026  Samuel Martineau, GNU General Public License v3
;;
;;  Loaded by Installer\Console\Bench.lsp, first of the test files: the startup runs as in
;;  a drawing that opens (AutoCAD loads AggioCad.mnl with the menu of the host, which the
;;  Core Console has not), then its warnings and the files it could not load are checked.
;;  The steps that need ActiveX or a window fail here by design: they are INFO lines, not
;;  failures. What a step that fails here leaves undefined is skipped by the tests after.

(Bench:Test "Startup" "AGLB.txt found on the support path"
            '(lambda () (Bench:True (findfile "AGLB.txt") "(findfile \"AGLB.txt\")"))
)

(Bench:Test "Startup" "AggioCad.mnl loads"
            '(lambda ()
               (load (Bench:Path "Contents\\Resources\\AggioCad.mnl"))
               (Bench:True dyl:startup "dyl:startup defined")
             )
)

(Bench:Test "Startup" "The startup runs to its end"
            '(lambda (/ res)
               (if (not dyl:startup)
                 (Bench:Skip "AggioCad.mnl did not load")
               )
               ;;  Caught here, so that an error of ActiveX that stops it is a failure, not
               ;;  a test skipped: the startup must reach its end in the Core Console too:
               (if (vl-catch-all-error-p (setq res (vl-catch-all-apply 'dyl:startup nil)))
                 (Bench:Fail (strcat "stopped by: " (vl-catch-all-error-message res)))
               )
               ;;  The last functions it defines (the Settings region), and its summary:
               (Bench:True Agl:SetSync "Agl:SetSync defined")
               (Bench:True c:Agl-Settings "c:Agl-Settings defined")
               (Bench:True *agl:startms* "*agl:startms* (its time)")
               (foreach w *agl:startwarn* (Bench:Info "Startup warning" w))
               (foreach n *agl:startnote* (Bench:Info "Startup note" n))
             )
)

(Bench:Test "Startup" "Every Remote file loads"
            '(lambda (/ errs)
               (if (not Agl:LoadDirs)
                 (Bench:Skip "the startup stopped before Agl:LoadDirs")
               )
               ;;  A file stopped by ActiveX missing is an INFO line (the Load tests skip it):
               (foreach e (reverse *agl:loaderrs*)
                 (if (and (not *bench:com*) (Bench:ComError-p e))
                   (Bench:Info "Not loaded, needs ActiveX" e)
                   (setq errs (cons e errs))
                 )
               )
               (Bench:Equal (reverse errs) nil "files not loaded (*agl:loaderrs*)")
             )
)

(Bench:Test "Startup" "The paths of the host"
            '(lambda ()
               (Bench:Equal (strcase *agl:resources) (strcase (Bench:Path "Contents\\Resources")) "*agl:resources")
               (Bench:Equal (strcase *agl:res) (strcase (Bench:Path "Contents\\Resources\\Res")) "*agl:res")
               (Bench:True (vl-file-directory-p *agl:module) "*agl:module is a folder")
             )
)
