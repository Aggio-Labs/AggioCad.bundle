;; Commands.lsp - the test bench of AggioCad: run one command in the AutoCAD Core Console
;; Copyright (C) 2026  Samuel Martineau, GNU General Public License v3
;;
;;  Loaded after Bench.lsp by each script of Installer\Console\Commands.ps1, which starts a
;;  Core Console per command of the Startup Suite. Bench:CmdRun starts AggioCad as a drawing
;;  that opens, then calls the function of the command, its errors caught. The script gives
;;  the line BENCHINPUT after it: a command that asks a question gets that line as its
;;  answer, and Commands.ps1 sees it echoed in the output of the console between the marks
;;  <<BENCH RUN name>> and <<BENCH DONE>> (a command that asks is not a failure: the bench
;;  cannot answer it). The result is a line of *bench:out*, as the tests of Bench.lsp:
;;    PASS|ERROR|SKIP <tab> Command <tab> name <tab> milliseconds <tab> message

;;; Run the command name once, in a drawing where AggioCad has just started, and write its
;;; result: PASS when it ran to its end, ERROR with its message, SKIP when it needs ActiveX
;;; or a dialog box of the AutoCAD window (missing in the Core Console); ERROR too when the bench, the startup or the command
;;; itself is missing. Called by the script of Commands.ps1.
;;; name - the command, without its C: ("AGL-SETTINGS")
;;; Returns nothing (princ). Effects: those of the command, the file *bench:out*.
(defun Bench:CmdRun (name / res fn t0 ms msg status)
  (setq res (vl-catch-all-apply 'Bench:Setup nil))
  (cond
    ((vl-catch-all-error-p res)
     (Bench:Write (list "ERROR" "Command" name 0 (strcat "setup: " (vl-catch-all-error-message res))))
    )
    (*bench:stop* (Bench:Write (list "ERROR" "Command" name 0 *bench:stop*)))
    ((setq msg (Bench:Startup)) (Bench:Write (list "ERROR" "Command" name 0 (strcat "startup: " msg))))
    ((not (setq fn (Bench:CmdFunction name)))
     (Bench:Write (list "ERROR" "Command" name 0 "not defined, even after loading its file"))
    )
    (T
     (Bench:Write (list "RUN" "Command" name 0 ""))
     (princ (strcat "\n<<BENCH RUN " name ">>\n"))
     (setq t0  (getvar "MILLISECS")
           res (vl-catch-all-apply fn nil)
           ms  (- (getvar "MILLISECS") t0)
     )
     (princ "\n<<BENCH DONE>>\n")
     (cond
       ((not (vl-catch-all-error-p res)) (setq status "PASS" msg ""))
       ((and (not *bench:com*) (Bench:ComError-p (setq msg (vl-catch-all-error-message res))))
        (setq status "SKIP" msg (strcat "needs ActiveX, missing in the Core Console (" msg ")"))
       )
       ((Bench:WindowError-p msg)
        (setq status "SKIP" msg (strcat "needs the AutoCAD window, missing in the Core Console (" msg ")"))
       )
       ((setq status "ERROR" msg (vl-catch-all-error-message res)))
     )
     (Bench:Write (list status "Command" name ms msg))
    )
  )
  (princ)
)
