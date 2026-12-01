ALTER TABLE "Devices" ALTER COLUMN "LastHeartbeatAt" DROP DEFAULT;
UPDATE "Devices" SET "LastHeartbeatAt" = NULL;