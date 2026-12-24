# Open For Business for The Sims 3 0.40.7

This release includes 0.40.5 and 0.40.6, so it covers every change since 0.40.4.

## Installation
1. Close the game.
2. Put `Elanvr_OpenForBusiness_TS3.package` in your `Mods/Packages` folder, replacing the previous version. It is a single, complete package.

## New
- **Waiting for the host:** when your active Sim waits at the restaurant podium, the queue shows "Waiting to Be Served". Cancel it to leave the line and drop the table request.
- **Mixed businesses:** while your Sim is using one service, the interactions of the others are greyed out with a tooltip that says why (for example, "Finish your restaurant visit to do this."). They used to disappear. This covers buying products, clothes and pets, requesting styling and asking for a table.

## Fixed
- **Waiters** can pick up an empty plate while the diner is still seated. They no longer complain that there is no room.
- **The repo man** no longer takes the pieces made with the awning tool. Other internal pieces of the mod are protected too: the lemonade cup and spoon, the massage oil and stones, and the workbench robot bodies. Awnings bought from the catalog can still be repossessed, like any other object.
- **Clothing, uniform and salon windows** no longer leave empty spaces in the option grid. Only the end of the last page can have free slots.
- **Create a Style:** after you accept a design, the selected thumbnail shows it when buying clothes, in uniforms, and for salon glasses and hats. Click the thumbnail again to go back to the original design.

The new texts are translated into the mod's 23 languages.

## Testing
- All 59 automated test suites pass.
- Checked in the game: cancelling the wait for the host, clearing plates with diners seated, the option grids when buying clothes, in uniforms and in the salon, and recolored thumbnails for shirts and glasses.
- Not yet checked in the game: a repo man visit, the greyed-out interactions in mixed businesses, and recolored thumbnails in the shopping basket and for hats.
