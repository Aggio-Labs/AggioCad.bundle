;; 20-Load.lsp - tests of the bench: every Lisp file of the bundle loads alone
;; Copyright (C) 2026  Samuel Martineau, GNU General Public License v3
;;
;;  Loaded by Installer\Console\Bench.lsp after 10-Startup.lsp: a test per file of the Remote
;;  folders (the host, the Dynalisp module, then the library modules LeeMac and gileCAD,
;;  loaded on demand in AutoCAD), then of the Apps folders, in the order AggioCad loads
;;  them. Loading a file defines its functions and commands and runs its few top-level forms;
;;  an error there is the error a user would get when its command first runs. The files of
;;  MyTools, the module of the user, are not committed and not tested.

;;; Load a Lisp file of the bundle, its errors left to the test that calls it.
;;; file - its full path
;;; Returns what load returns. Effect: the functions and globals of the file.
(defun Bench:LoadFile (file)
  (load file)
)

(foreach dir '("Contents\\Resources\\Remote"
               "Contents\\Modules\\Dynalisp\\Remote"
               "Contents\\Modules\\LeeMac\\Remote"
               "Contents\\Modules\\gileCAD\\Remote"
               "Contents\\Resources\\Apps"
               "Contents\\Modules\\Dynalisp\\Apps"
               "Contents\\Modules\\LeeMac\\Apps"
              )
  (foreach file (Bench:LspFiles (Bench:Path dir))
    (Bench:Test "Load"
                (substr file (+ 2 (strlen *bench:root*)))
                (list 'lambda nil (list 'Bench:LoadFile file))
    )
  )
)
