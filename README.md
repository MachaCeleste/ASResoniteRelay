# AltStream Resonite Relay
## Installation
1. Download and run the latest [release](https://github.com/MachaCeleste/ASResoniteRelay/releases)
2. Create your datacrypt password (do not lose this to prevent data loss)
3. OPTIONAL: Enter your AltStream password to utilize full auth
4. Get the `Celestial Corp>ASResoniteRelay` public folder in game (resrec:///U-1sVRtMDWzVw/R-454331A46D6EB74A6FECF609B4BB758AE319344AB3B8078453FE818A70E486BB)
5. Open the panel and allow the websocket to run
6. Setup Flux inside the `EventActions`

Open any of the action types and edit the flux inside the child slot ex. `EventActions/Raid/raid_received` and just use the `DynamicImpulseReceiver` to call your actions

## Note:
For redemptions copy the template and rename the slot to `redemption.{redemptionName}` based on the redemption name on altstream ex. `redemption.Lose the glasses`
