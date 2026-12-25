# Open For Business for The Sims 3 0.40.8

A fix for restaurants. Recommended for anyone using 0.40.5, 0.40.6 or 0.40.7.

## Installation
1. Close the game.
2. Put `Elanvr_OpenForBusiness_TS3.package` in your `Mods/Packages` folder, replacing the previous version. It is a single, complete package.

## Fixed
- **Waiters no longer get stuck next to a table that is missing chairs.** At a table with an empty chair place (for example, two chairs at a table for four), the waiter could not pick up the plate and kept trying. The table stayed occupied even after the customers had paid. This bug was introduced in 0.40.5.

You should not need a new save for this fix: the waiter tries again to clear the plates that were left behind.

## Testing
- All 59 automated test suites pass, including new cases for tables with missing chairs.
- Checked in the game, in a test restaurant: the waiter cleared plates at tables with missing chairs, also with the diner still seated, and the tables became free.
- Not yet checked: an existing save where a waiter was already stuck.
