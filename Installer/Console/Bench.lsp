;; Bench.lsp - the test bench of AggioCad, run in the AutoCAD Core Console (accoreconsole.exe)
;; Copyright (C) 2026  Samuel Martineau
;;
;; This program is free software: you can redistribute it and/or modify
;; it under the terms of the GNU General Public License as published by
;; the Free Software Foundation, either version 3 of the License, or
;; (at your option) any later version.
;;
;; This program is distributed in the hope that it will be useful,
;; but WITHOUT ANY WARRANTY; without even the implied warranty of
;; MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.  See the
;; GNU General Public License for more details.
;;
;; You should have received a copy of the GNU General Public License
;; along with this program.  If not, see <https://www.gnu.org/licenses/>.
;;
;;-------------------------=={ End of Licence }==------------------------;;

;;  Loaded by the script that Installer\Console\Run.ps1 writes and gives to the AutoCAD Core
;;  Console, AutoCAD without its window: the script sets the globals below, loads this file,
;;  then calls Bench:Main. Never loaded by AggioCad itself, nor installed.
;;
;;  The tests are in Installer\Console\Tests, a Lisp file per topic, loaded in the order of
;;  their names (10-Startup.lsp first: the startup of AggioCad, then the files loaded one by
;;  one, then the topics). A test file only adds its tests, with Bench:Test:
;;
;;    (Bench:Test "Csv" "Split on the separator"
;;                '(lambda () (Bench:Equal (Agl:LM:str->lst "a;b" ";") '("a" "b") "cells"))
;;    )
;;
;;  A test checks with Bench:Equal and Bench:True (a check that fails is noted and the test
;;  goes on), stops with Bench:Fail, or with Bench:Skip when it cannot run here. An error is
;;  noted as such; an error of an ActiveX function (vla-, vlax-) makes the test skipped
;;  instead when ActiveX is missing (in the Core Console, vlax-get-acad-object gives nil).
;;
;;  The results are written to *bench:out*, a line per test as it ends (UTF-8, tabs):
;;    PASS|FAIL|ERROR|SKIP <tab> group <tab> name <tab> milliseconds <tab> message
;;  a RUN line before each test (the last one names the test that was running when the
;;  console stopped), INFO lines (the version of AutoCAD...), and END once every test ran.
;;  Run.ps1 reads them back and prints the summary.
;;
;;  Set by the script before this file loads:
;;    *bench:root*   the folder of the bundle (AggioCad.bundle), its separators backslashes
;;    *bench:work*   the folder of this run, for the files a test writes
;;    *bench:out*    the file of the results
;;    *bench:filter* the tests to run, a wcmatch pattern of "<group>: <name>" ("*", "Csv*")
;;    *bench:core*   T to load AggioCad.Core.dll (NETLOAD) before the tests, nil not to

(vl-load-com)

;;  The tests added by the test files, ((group name function) ...), the last added first:
(setq *bench:tests* nil)

;;---------------------------=={ Results }==----------------------------;;

;;; The text str on one line: its tabs and line breaks made spaces, cut to 400 characters,
;;; so that a message keeps its result line readable.
;;; str - a string, or any value (printed as AutoLISP prints it)
;;; Returns the string.
(defun Bench:Flat (str)
  (if (/= 'STR (type str))
    (setq str (vl-prin1-to-string str))
  )
  (setq str (vl-string-translate "\t\r\n" "   " str))
  (if (> (strlen str) 400)
    (strcat (substr str 1 397) "...")
    str
  )
)

;;; Add a line to the file of the results (*bench:out*), in UTF-8.
;;; cells - the cells of the line, strings or numbers, joined with tabs
;;; Returns nil. Effect: the file *bench:out*.
(defun Bench:Write (cells / des)
  (if (setq des (open *bench:out* "a" "utf8"))
    (progn
      (write-line (substr (apply 'strcat (mapcar '(lambda (c) (strcat "\t" (Bench:Flat c))) cells)) 2)
                  des
      )
      (close des)
    )
  )
  nil
)

;;; Note a fact on this run (the version of AutoCAD, a warning of the startup...) in the
;;; results, as an INFO line, shown by Run.ps1 and never counted as a test.
;;; name - what it is
;;; msg  - its value
;;; Returns nil. Effect: the file *bench:out*.
(defun Bench:Info (name msg)
  (Bench:Write (list "INFO" "Bench" name 0 msg))
)

;;---------------------------=={ Checks }==-----------------------------;;

;;; Add a test, run later by Bench:Main in the order the tests were added.
;;; group - the topic, its name in the results ("Csv")
;;; name  - what it checks, unique in its group
;;; fn    - a function of no argument, quoted ('(lambda () ...)), that runs the checks
;;; Returns the name. Effect: *bench:tests*.
(defun Bench:Test (group name fn)
  (setq *bench:tests* (cons (list group name fn) *bench:tests*))
  name
)

;;; Check that got is what was expected (equal, with a tolerance of 1e-9 on the numbers).
;;; A check that fails is noted in the result of the test, which goes on.
;;; got  - the value the code gave
;;; want - the value expected
;;; what - what is checked, in the message when it fails
;;; Returns T when it is. Effect: *bench:fails*, the failures of the running test.
(defun Bench:Equal (got want what)
  (if (equal got want 1e-9)
    T
    (progn
      (setq *bench:fails* (cons (strcat what ": got " (vl-prin1-to-string got) ", expected "
                                        (vl-prin1-to-string want)
                                )
                                *bench:fails*
                          )
      )
      nil
    )
  )
)

;;; Check that val is not nil; a check that fails is noted, as with Bench:Equal.
;;; val  - the value checked
;;; what - what is checked, in the message when it fails
;;; Returns T when it is not nil. Effect: *bench:fails*.
(defun Bench:True (val what)
  (if val
    T
    (progn (setq *bench:fails* (cons (strcat what ": nil") *bench:fails*)) nil)
  )
)

;;; Stop the running test as failed.
;;; why - what went wrong
;;; Never returns (exit). Effect: *bench:fails*.
(defun Bench:Fail (why)
  (setq *bench:fails* (cons why *bench:fails*))
  (exit)
)

;;; Stop the running test as skipped: what it checks cannot run in the Core Console, or the
;;; bench was asked not to (-NoCore).
;;; why - why it cannot run
;;; Never returns (exit). Effect: *bench:skip*.
(defun Bench:Skip (why)
  (setq *bench:skip* why)
  (exit)
)

;;; The full path of a file of the bundle.
;;; rel - its path in the bundle, with backslashes ("Contents\\Resources\\AggioCad.mnl")
;;; Returns the path.
(defun Bench:Path (rel)
  (strcat *bench:root* "\\" rel)
)

;;; The Lisp files of a folder and of its sub-folders, the files of a folder first, each list
;;; in the order of the names (the order AggioCad loads them, see Agl:LoadDirs).
;;; dir - the full path of the folder
;;; Returns the full paths, nil when the folder does not exist.
(defun Bench:LspFiles (dir)
  (append
    (mapcar '(lambda (f) (strcat dir "\\" f)) (acad_strlsort (cond ((vl-directory-files dir "*.lsp" 1)) ('()))))
    (apply 'append
           (mapcar '(lambda (d) (Bench:LspFiles (strcat dir "\\" d)))
                   (acad_strlsort (vl-remove-if '(lambda (d) (wcmatch d ".,..")) (cond ((vl-directory-files dir nil -1)) ('()))))
           )
    )
  )
)

;;-------------------------=={ Commands }==----------------------------;;

;;; The commands of the Startup Suite of the bundle (Contents\Resources\StartupSuite.csv)
;;; whose module is committed with it: AggioCad, Dynalisp and LeeMac (MyTools is the module
;;; of the user, never committed). Read with Agl:CsvRead: the startup must have run.
;;; Returns a list of (name file module), name without its C:, file its full path, in the
;;; order of the file; kept in *bench:suite* for the run.
(defun Bench:SuiteCommands ()
  (if *bench:suite*
    *bench:suite*
    (setq *bench:suite* (Bench:SuiteRead))
  )
)

;;; The commands of Bench:SuiteCommands, read from the file.
;;; Returns them, as Bench:SuiteCommands.
(defun Bench:SuiteRead (/ roots root)
  (setq roots '(("AGGIOCAD" . "Contents\\Resources")
                ("DYNALISP" . "Contents\\Modules\\Dynalisp")
                ("LEEMAC" . "Contents\\Modules\\LeeMac")
               )
  )
  (vl-remove nil
             (mapcar '(lambda (row)
                        (if (and (setq root (cdr (assoc (strcase (nth 5 row)) roots)))
                                 (wcmatch (strcase (nth 1 row)) "C:*")
                            )
                          (list (strcase (substr (nth 1 row) 3))
                                (Bench:Path (strcat root (substr (nth 8 row) (1+ (strlen (nth 5 row))))))
                                (nth 5 row)
                          )
                        )
                      )
                     (Agl:CsvRead (Bench:Path "Contents\\Resources\\StartupSuite.csv") 9)
             )
  )
)

;;; The function of the command name, its file of the Startup Suite loaded first when it is
;;; not defined yet (an error of the file is left to the caller to see: it stays undefined).
;;; name - the command, without its C: ("AGL-SETTINGS")
;;; Returns the symbol of its function (C:AGL-SETTINGS), nil when it is still not defined.
(defun Bench:CmdFunction (name / sym file)
  (setq sym (read (strcat "C:" name)))
  (if (and (not (eval sym)) (setq file (cadr (assoc (strcase name) (Bench:SuiteCommands)))))
    (vl-catch-all-apply 'load (list file))
  )
  (if (eval sym) sym)
)

;;; Start AggioCad as a drawing that opens: load AggioCad.mnl of the bundle, then run its
;;; startup (what 10-Startup.lsp checks).
;;; Returns nil when the startup ran to its end, else what stopped it.
(defun Bench:Startup (/ res)
  (cond
    ((vl-catch-all-error-p
       (setq res (vl-catch-all-apply 'load (list (Bench:Path "Contents\\Resources\\AggioCad.mnl"))))
     )
     (strcat "AggioCad.mnl: " (vl-catch-all-error-message res))
    )
    ((not dyl:startup) "AggioCad.mnl did not define dyl:startup")
    ((vl-catch-all-error-p (setq res (vl-catch-all-apply 'dyl:startup nil)))
     (vl-catch-all-error-message res)
    )
  )
)

;;--------------------------=={ The run }==-----------------------------;;

;;; T when ActiveX works here: in the Core Console, vlax-get-acad-object gives nil (or
;;; fails), so the vla- functions get nil, which AutoCAD itself never does.
;;; Returns T or nil.
(defun Bench:ComOn-p ()
  (= 'VLA-OBJECT (type (vl-catch-all-apply 'vlax-get-acad-object nil)))
)

;;; T when the error message msg comes from ActiveX missing (a vla- or vlax- function not
;;; defined, or given the nil an ActiveX object is here).
;;; msg - the message of the error
;;; Returns T or nil.
(defun Bench:ComError-p (msg)
  (wcmatch (strcase msg) "*VLA-*,*VLAX-*,*VLR-*,*ACTIVEX*,*AUTOMATION ERROR*")
)

;;; True when the error message msg says that a function of the AutoCAD window is missing:
;;; the Core Console has no dialog box (INITDIA, ACAD_COLORDLG...) nor STARTAPP.
;;; msg - the message of the error
;;; Returns T or nil.
(defun Bench:WindowError-p (msg)
  (wcmatch (strcase msg)
           "*INITDIA*,*STARTAPP*,*ACAD_COLORDLG*,*ACAD_TRUECOLORDLG*,*ACAD_HELPDLG*"
  )
)

;;; Run one test and write its result line.
;;; tst - the test, (group name function)
;;; Returns its status, "PASS", "FAIL", "ERROR" or "SKIP". Effects: those of the test, the
;;; file *bench:out*, *bench:fails* and *bench:skip*.
(defun Bench:RunOne (tst / t0 res ms status msg)
  (setq *bench:fails* nil
        *bench:skip*  nil
  )
  (Bench:Write (list "RUN" (car tst) (cadr tst) 0 ""))
  (setq t0  (getvar "MILLISECS")
        res (vl-catch-all-apply (caddr tst) nil)
        ms  (- (getvar "MILLISECS") t0)
  )
  (cond
    (*bench:skip* (setq status "SKIP" msg *bench:skip*))
    (*bench:fails*
     (setq status "FAIL"
           msg    (substr (apply 'strcat (mapcar '(lambda (f) (strcat "; " f)) (reverse *bench:fails*))) 3)
     )
    )
    ((not (vl-catch-all-error-p res)) (setq status "PASS" msg ""))
    ((and (not *bench:com*) (Bench:ComError-p (setq msg (vl-catch-all-error-message res))))
     (setq status "SKIP" msg (strcat "needs ActiveX, missing in the Core Console (" msg ")"))
    )
    ((setq status "ERROR" msg (vl-catch-all-error-message res)))
  )
  (Bench:Write (list status (car tst) (cadr tst) ms msg))
  status
)

;;; Load the AggioCad.Core.dll of this AutoCAD (Net10 for AutoCAD 2027 and later), as the
;;; autoloader does at startup.
;;; Returns nil when it is loaded, else what went wrong. Effect: AutoCAD (NETLOAD).
(defun Bench:CoreLoad (/ dll res)
  (setq dll (Bench:Path (if (>= (atof (getvar "ACADVER")) 26.0)
                          "Contents\\Resources\\Net10\\AggioCad.Core.dll"
                          "Contents\\Resources\\AggioCad.Core.dll"
                        )
            )
  )
  (cond
    (Agl:Data nil)
    ((not (findfile dll)) (strcat dll " not found"))
    ;;  command-s in a lambda: command itself cannot be applied (bad order function):
    ((vl-catch-all-error-p
       (setq res (vl-catch-all-apply '(lambda () (command-s "_.NETLOAD" dll)) nil))
     )
     (vl-catch-all-error-message res)
    )
    ((not Agl:Data) (strcat "NETLOAD " dll " did not define Agl:Data"))
  )
)

;;; The folders of a support path, in their order.
;;; str - the support path, folders divided by ";"
;;; Returns the folders, the empty ones left out.
(defun Bench:Split (str / pos lst)
  (while (setq pos (vl-string-search ";" str))
    (setq lst (cons (substr str 1 pos) lst)
          str (substr str (+ 2 pos))
    )
  )
  (vl-remove "" (reverse (cons str lst)))
)

;;; T when the folder dir of the support path belongs to another AggioCad than the bundle
;;; tested: the one installed in ApplicationPlugins, which the autoloader of AutoCAD may add
;;; to the support path of the Core Console too, or any folder that has its own AGLB.txt.
;;; dir - the folder
;;; Returns T or nil.
(defun Bench:Foreign-p (dir / up)
  (setq up (strcase dir))
  (and (not (vl-string-search (strcase *bench:root*) up))
       (or (vl-string-search "\\AGGIOCAD.BUNDLE" up)
           (vl-string-search "\\DYNALISP.BUNDLE" up)
           (findfile (strcat dir "\\AGLB.txt"))
       )
  )
)

;;; Get AutoCAD ready for the tests: the Resources folder of the bundle first on the support
;;; path (AggioCad.mnl finds itself from AGLB.txt there), without the folders of another
;;; AggioCad (Bench:Foreign-p), AggioCad.Core.dll loaded when *bench:core* says so, and INFO
;;; lines on what the tests run in. When AGLB.txt is still found elsewhere, *bench:stop*
;;; says so: the startup would use, and write in, that other AggioCad.
;;; Returns nil. Effects: the support path of the isolated profile, AutoCAD (NETLOAD),
;;; *bench:com*, *bench:stop*, the file *bench:out*.
(defun Bench:Setup (/ res dirs gone beacon)
  (setq *bench:com*  (Bench:ComOn-p)
        *bench:stop* nil
        res          (Bench:Path "Contents\\Resources")
        dirs         (Bench:Split (cond ((getenv "ACAD")) ("")))
        gone         (vl-remove-if-not 'Bench:Foreign-p dirs)
        dirs         (vl-remove-if '(lambda (d) (or (member d gone) (= (strcase d) (strcase res)))) dirs)
  )
  (setenv "ACAD" (apply 'strcat (cons res (mapcar '(lambda (d) (strcat ";" d)) dirs))))
  (foreach d gone
    (Bench:Info "Support path, left out" d)
  )
  (setq beacon (findfile "AGLB.txt"))
  (if (/= (strcase (cond (beacon) (""))) (strcase (strcat res "\\AGLB.txt")))
    (setq *bench:stop* (strcat "AGLB.txt found at " (cond (beacon) ("no place"))
                               ", not in the bundle tested: the tests are not run"
                       )
    )
  )
  (Bench:Info "AutoCAD" (strcat (getvar "ACADVER") " " (getvar "PRODUCT") " (" (getvar "PROGRAM") ")"))
  (Bench:Info "Bundle" *bench:root*)
  (Bench:Info "ActiveX"
              (if *bench:com*
                "available"
                (strcat "missing (vlax-get-acad-object gave "
                        (vl-prin1-to-string (vl-catch-all-apply 'vlax-get-acad-object nil))
                        "): the tests that need it are skipped"
                )
              )
  )
  (Bench:Info "AGLB.txt" (cond ((findfile "AGLB.txt")) ("not on the support path")))
  (Bench:Info "Core before NETLOAD" (if Agl:Data "loaded (by the autoloader)" "not loaded"))
  (cond
    ((not *bench:core*) (Bench:Info "AggioCad.Core.dll" "not loaded (-NoCore)"))
    ((vl-catch-all-error-p (setq res (vl-catch-all-apply 'Bench:CoreLoad nil)))
     (Bench:Write (list "ERROR" "Bench" "Core" 0 (vl-catch-all-error-message res)))
    )
    ((Bench:Info "AggioCad.Core.dll" (cond (res) ("loaded"))))
  )
  nil
)

;;; Load the test files of Installer\Console\Tests, in the order of their names; a file that
;;; does not load is an ERROR line of the group Tests.
;;; Returns nil. Effects: *bench:tests*, the file *bench:out*.
(defun Bench:LoadTests (/ dir res)
  (setq dir (Bench:Path "Installer\\Console\\Tests"))
  (foreach f (acad_strlsort (cond ((vl-directory-files dir "*.lsp" 1)) ('())))
    (if (vl-catch-all-error-p (setq res (vl-catch-all-apply 'load (list (strcat dir "\\" f)))))
      (Bench:Write (list "ERROR" "Tests" f 0 (vl-catch-all-error-message res)))
    )
  )
)

;;; Run the bench: get AutoCAD ready, load the test files, run each test whose
;;; "<group>: <name>" matches *bench:filter*, then write END. Called by the script of Run.ps1.
;;; Returns nothing (princ). Effects: those of the tests, the file *bench:out*.
(defun Bench:Main (/ res pat)
  ;;  A setup that stops is noted, and the tests still run (those that need what it did not
  ;;  do fail or skip themselves), but never with another AggioCad found first (*bench:stop*):
  (if (vl-catch-all-error-p (setq res (vl-catch-all-apply 'Bench:Setup nil)))
    (Bench:Write (list "ERROR" "Bench" "Setup" 0 (vl-catch-all-error-message res)))
  )
  (setq res (if *bench:stop*
              (Bench:Write (list "ERROR" "Bench" "Setup" 0 *bench:stop*))
              (vl-catch-all-apply
              '(lambda ()
                 (Bench:LoadTests)
                 (setq pat (strcase (cond (*bench:filter*) ("*"))))
                 (foreach tst (reverse *bench:tests*)
                   (if (wcmatch (strcase (strcat (car tst) ": " (cadr tst))) pat)
                     (Bench:RunOne tst)
                   )
                 )
               )
              nil
              )
            )
  )
  (if (vl-catch-all-error-p res)
    (Bench:Write (list "ERROR" "Bench" "Main" 0 (vl-catch-all-error-message res)))
  )
  (Bench:Write (list "END" "Bench" "" 0 ""))
  (princ)
)
