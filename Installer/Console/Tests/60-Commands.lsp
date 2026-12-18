;; 60-Commands.lsp - tests of the bench: every command named by AggioCad exists
;; Copyright (C) 2026  Samuel Martineau, GNU General Public License v3
;;
;;  Loaded by Installer\Console\Bench.lsp. Its tests run after the startup test: each
;;  command of the Startup Suite whose module is committed (Bench:SuiteCommands) is defined
;;  once its file is loaded; each alias, ribbon button and right-click menu item names a
;;  command of the Startup Suite or of AutoCAD. Running each command is the work of
;;  Installer\Console\Commands.ps1, a Core Console per command.

;;; The names of every command of the Startup Suite, MyTools included, without their C:.
;;; Returns them, in capitals.
(defun Bench:SuiteNames ()
  (mapcar '(lambda (row) (strcase (vl-string-left-trim "Cc:" (cadr row))))
          (Agl:CsvRead (Bench:Path "Contents\\Resources\\StartupSuite.csv") 2)
  )
)

;;; The commands a file names in its column col that are neither commands of the Startup
;;; Suite, nor commands defined in the drawing (the commands of the custom presets), nor
;;; commands of AutoCAD (getcname).
;;; rel - the file, relative to the bundle
;;; col - the name of its column of commands
;;; Returns the names not found, nil when every name is found.
(defun Bench:UnknownCommands (rel col / file head idx names)
  (setq file  (Bench:Path rel)
        head  (mapcar 'strcase (Agl:CsvHead file))
        idx   (vl-position (strcase col) head)
        names (Bench:SuiteNames)
  )
  (if (not idx)
    (list (strcat "no column " col))
    (vl-remove-if '(lambda (cmd)
                     (or (= "" cmd)
                         (member (strcase cmd) names)
                         (eval (read (strcat "C:" cmd)))
                         (getcname cmd)
                     )
                   )
                  (mapcar '(lambda (row) (vl-string-left-trim "Cc:" (nth idx row)))
                          (Agl:CsvRead file (length head))
                  )
    )
  )
)

(Bench:Test "Commands" "Every command of the Startup Suite is defined"
            '(lambda (/ bad)
               (if (not Agl:CsvRead)
                 (Bench:Skip "the startup did not define Agl:CsvRead")
               )
               (foreach cmd (Bench:SuiteCommands)
                 (cond
                   ((not (findfile (cadr cmd)))
                    (setq bad (cons (strcat (car cmd) ": no file " (cadr cmd)) bad))
                   )
                   ((not (Bench:CmdFunction (car cmd)))
                    (setq bad (cons (strcat (car cmd) ": not defined by " (cadr cmd)) bad))
                   )
                 )
               )
               (Bench:Info "Commands of the Startup Suite" (itoa (length (Bench:SuiteCommands))))
               (Bench:Equal (reverse bad) nil "commands missing")
             )
)

(Bench:Test "Commands" "Every alias names a command"
            '(lambda ()
               (if (not Agl:CsvRead)
                 (Bench:Skip "the startup did not define Agl:CsvRead")
               )
               (Bench:Equal (Bench:UnknownCommands "Contents\\Resources\\Aliases.csv" "Command")
                            nil
                            "commands of Aliases.csv not found"
               )
             )
)

(foreach rel '("Installer\\Ribbon\\Ribbon.csv"
               "Installer\\Ribbon\\AggioDevs\\Ribbon.csv"
               "Contents\\Modules\\Dynalisp\\Ribbon\\Ribbon.csv"
               "Installer\\Ribbon\\ContextMenus.csv"
              )
  (Bench:Test "Commands"
              (strcat "Every command of " rel " exists")
              (list 'lambda
                    nil
                    '(if (not Agl:CsvRead)
                       (Bench:Skip "the startup did not define Agl:CsvRead")
                     )
                    (list 'Bench:Equal (list 'Bench:UnknownCommands rel "Command") nil "commands not found")
              )
  )
)
