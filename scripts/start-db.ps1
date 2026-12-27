$mysqld = "C:\Users\kamdz\mysql\extract\PFiles64\MySQL\MySQL Server 8.4\bin\mysqld.exe"
$mysql = "C:\Users\kamdz\mysql\extract\PFiles64\MySQL\MySQL Server 8.4\bin\mysql.exe"
$ini = "C:\Users\kamdz\mysql\my.ini"

if (-not (Test-Path $mysqld)) {
    Write-Error "MySQL was not found. Install MySQL 8 or run docker compose up -d."
    exit 1
}

$listening = Get-NetTCPConnection -LocalPort 3306 -State Listen -ErrorAction SilentlyContinue
if ($listening) {
    $version = & $mysql -u qa -pqa_dev_password --protocol=tcp -N -e "SELECT VERSION();" 2>$null
    if ($version -match "MariaDB") {
        Write-Error "MariaDB is listening on port 3306. Stop it and start MySQL."
        exit 1
    }

    Write-Host "MySQL is already listening on port 3306 ($version)."
    exit 0
}

Start-Process -FilePath $mysqld -ArgumentList "--defaults-file=`"$ini`"","--console" -WindowStyle Hidden
Start-Sleep -Seconds 4
$version = & $mysql -u root --protocol=tcp -N -e "SELECT VERSION();"
Write-Host "MySQL $version started on localhost:3306."
