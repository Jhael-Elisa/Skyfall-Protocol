
$path = "C:\6toSEM\GAME\Skyfall Protocol\.git"
$acl = Get-Acl $path
$acl.SetAccessRuleProtection($true, $true)
# Remove deny rules
$denyRules = $acl.Access | Where-Object {$_.AccessControlType -eq "Deny"}
foreach ($rule in $denyRules) {
    $acl.RemoveAccessRule($rule)
}
# Add allow rule for current user
$rule = New-Object System.Security.AccessControl.FileSystemAccessRule("LAPTOP-LD2HBRLG\CodexSandboxOffline", "FullControl", "ContainerInherit,ObjectInherit", "None", "Allow")
$acl.AddAccessRule($rule)
Set-Acl $path $acl

